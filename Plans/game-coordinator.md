# Plan: `GameCoordinator` and core primitives

This document specifies the first implementation task for the core engine: introducing a `GameCoordinator` in `core/` and defining the minimal set of core types:

* `GameState`
* `PlayerInput`
* `Observation`
* `Activity`
* `Effect`

All of these use the **tagged union** pattern: a `Kind` enum plus a strongly-typed payload record.

The goal of this plan is to:

* Establish the public API between Unity adapters and core.
* Implement a simple `Step` loop that wires these nouns together.
* Provide an inbox mechanism (`AddInput`, `AddObservation`) for engine-side code to feed data into the core each frame.
* Keep logic minimal but structurally correct so later tasks can plug in concrete systems (rotation, junk spawning, sanity, etc.).

This plan is fully specified. Do not improvise beyond what is written here.

---

## 1. File and namespace layout

**New file:**

* `core/GameCoordinator.cs`

**Namespace:**

* Use a root namespace `Hoarder.Core`.
* All types defined in this plan live under `Hoarder.Core`.

This file will contain:

* The `GameCoordinator` class.
* The `GameState` record.
* The DTOs and enums for `PlayerInput`, `Observation`, `Activity`, `Effect` and their payloads.

Later tasks may split these types into separate files, but **this plan** keeps them co-located in `GameCoordinator.cs`.

---

## 2. Core types (tagged unions)

Every event-like type (`PlayerInput`, `Observation`, `Activity`, `Effect`) follows the same pattern:

* A `Kind` enum that identifies the variant.
* A payload record type per variant, all inheriting from a common abstract payload base.

### 2.1 `GameState`

`GameState` is the authoritative snapshot of the game world.

For this plan, define:

```csharp
public sealed record GameState(
    float GameTime,
    IReadOnlyList<Activity> Activities
);
```

* `GameTime` – cumulative game time in seconds.
* `Activities` – list of currently active `Activity` instances.

Create a simple static factory for an initial state:

```csharp
public static GameState CreateInitial() =>
    new GameState(
        GameTime: 0f,
        Activities: Array.Empty<Activity>()
    );
```

### 2.2 `PlayerInput`

A `PlayerInput` is a discrete intention from the player.

Define:

```csharp
public enum PlayerInputKind {
    None = 0,
    RotateLeft = 1,
    RotateRight = 2
}

public abstract record PlayerInputPayload;

public sealed record EmptyPlayerInputPayload() : PlayerInputPayload;

public sealed record PlayerInput(
    PlayerInputKind Kind,
    PlayerInputPayload Payload
);
```

For this plan, all concrete inputs (`RotateLeft`, `RotateRight`) use `EmptyPlayerInputPayload`. Additional payload types will be introduced in later plans; do not add them here.

### 2.3 `Observation`

An `Observation` is a summarized fact from the engine/physics.

Define:

```csharp
public enum ObservationKind {
    None = 0,
    // JunkTransformUpdated and other concrete kinds will be added in later plans.
}

public abstract record ObservationPayload;

public sealed record EmptyObservationPayload() : ObservationPayload;

public sealed record Observation(
    ObservationKind Kind,
    ObservationPayload Payload
);
```

For this plan there are no concrete `ObservationKind` variants beyond `None`. The type exists so that the coordinator and `Step` signature are fixed.

### 2.4 `Activity`

An `Activity` represents a logical process that spans time.

Define:

```csharp
public enum ActivityKind {
    None = 0,
    // Rotation, UiOverlay, DumpBag, etc. will be added in later plans.
}

public abstract record ActivityPayload;

public sealed record EmptyActivityPayload() : ActivityPayload;

public readonly record struct ActivityId(Guid Value)
{
    public static ActivityId New() => new ActivityId(Guid.NewGuid());
}

public sealed record Activity(
    ActivityId Id,
    ActivityKind Kind,
    float StartAt,
    float EndAt,
    ActivityPayload Payload
);
```

For this plan, only `ActivityKind.None` exists; activities are structurally supported but not yet used for concrete behaviors.

### 2.5 `Effect`

An `Effect` is a one-time instruction from core to the engine.

Define:

```csharp
public enum EffectKind {
    None = 0,
    // SpawnJunk, DespawnJunk, PlaySfx, etc. will be added in later plans.
}

public abstract record EffectPayload;

public sealed record EmptyEffectPayload() : EffectPayload;

public sealed record Effect(
    EffectKind Kind,
    EffectPayload Payload
);
```

For this plan there are no concrete effect variants beyond `None`.

---

## 3. `GameCoordinator` API

`GameCoordinator` is the main entry point that engine/Unity code interacts with.

### 3.1 Responsibilities

* Own the current `GameState` instance.
* Expose an inbox for `PlayerInput` and `Observation` values.
* On each update tick, consume the inbox, run the core step logic, update `GameState`, and return a list of `Effect`s for the engine to handle.

### 3.2 Public surface

Define:

```csharp
public sealed class GameCoordinator {
    // Current game state (read-only from the perspective of callers)
    public GameState State { get; private set; }

    public GameCoordinator(GameState initialState);

    public void AddInput(PlayerInput input);
    public void AddObservation(Observation observation);

    public IReadOnlyList<Effect> Step(float dt);
}
```

Requirements:

* `State` must never be `null` after construction.
* `GameCoordinator` must not expose any mutating methods on `State`.
* `AddInput` and `AddObservation` must **only** enqueue into internal buffers; they must not modify `State`.

### 3.3 Internal inbox representation

Inside `GameCoordinator`, maintain:

```csharp
private readonly List<PlayerInput> _pendingInputs = new();
private readonly List<Observation> _pendingObservations = new();
private readonly List<Effect> _effectsBuffer = new();
```

Behavior:

* `AddInput` appends the provided `PlayerInput` to `_pendingInputs`.
* `AddObservation` appends the provided `Observation` to `_pendingObservations`.
* `Step(float dt)` must:

  1. Copy or move all entries from `_pendingInputs` and `_pendingObservations` into local lists.
  2. Clear `_pendingInputs` and `_pendingObservations` so they only contain new items after `Step` returns.
  3. Call an internal `StepInternal` with the current `State`, local inputs, local observations, and `dt`.
  4. Update `State` to the returned `GameState`.
  5. Return the list of `Effect`s produced by `StepInternal`.

`_effectsBuffer` can be reused across frames to avoid allocations; `Step` should clear it at the start of each call.

Thread-safety is **out of scope** for this plan. All usage is on the main thread.

---

## 4. Core step implementation

Implement a private method inside `GameCoordinator` that matches the conceptual core loop:

```csharp
private (GameState NewState, List<Effect> Effects) StepInternal(
    GameState state,
    IReadOnlyList<PlayerInput> inputs,
    IReadOnlyList<Observation> observations,
    float dt
);
```

`StepInternal` must follow these phases in order:

1. **Advance game time**

   * Compute `newGameTime = state.GameTime + dt`.
   * Produce a new `GameState` with `GameTime` set to `newGameTime` and the same `Activities` list for now.

2. **Apply observations**

   * Implement a helper:

     ```csharp
     private static GameState ApplyObservations(
         GameState state,
         IReadOnlyList<Observation> observations
     );
     ```

   * For this plan, `ApplyObservations` returns `state` unchanged.

3. **Process inputs**

   * Implement a helper:

     ```csharp
     private static GameState ApplyInputs(
         GameState state,
         IReadOnlyList<PlayerInput> inputs
     );
     ```

   * For this plan, `ApplyInputs` returns `state` unchanged.

4. **Advance activities**

   * Implement a helper:

     ```csharp
     private static GameState AdvanceActivities(
         GameState state,
         float dt,
         List<Effect> effects
     );
     ```

   * For this plan, `AdvanceActivities` must:

     * Read `state.GameTime`.
     * Remove any `Activity` whose `EndAt <= state.GameTime`.
     * Leave all other activities unchanged.
     * Not emit any `Effect`s (ignore the `effects` list for now).

5. **Run systems**

   * Implement a helper:

     ```csharp
     private static GameState RunSystems(
         GameState state,
         float dt,
         List<Effect> effects
     );
     ```

   * For this plan, `RunSystems` returns `state` unchanged and does not add any `Effect`s.

`StepInternal` must compose these helpers in a clear sequence and return the final `GameState` and the `effects` list that was passed through the phases.

---

## 5. Testing expectations

This plan defines structure only; a separate plan can introduce concrete tests. However, the implementation must satisfy these invariants:

* `GameCoordinator.State` is never `null` after construction.
* After each `Step(dt)` call:

  * `_pendingInputs` and `_pendingObservations` are empty.
  * `State.GameTime` has increased by exactly `dt` compared to its previous value.
  * No `Activity` in `State.Activities` has `EndAt <= State.GameTime`.
* `Step(dt)` never returns `null` and always returns a non-null `IReadOnlyList<Effect>`.

No additional behavior is required in this plan.

---

## 6. Out-of-scope

This plan intentionally does **not** implement:

* Concrete input behavior (rotation, bag interactions, etc.).
* Concrete observation kinds or logic.
* Concrete activity kinds beyond `None`.
* Concrete effect kinds beyond `None`.
* Any Unity-specific code or references.

Those will be handled by follow-up plans that extend the types introduced here without changing their fundamental shapes.
