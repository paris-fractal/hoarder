# AGENTS.md – hoarding game

This document onboards coding agents to the hoarding game project. Keep it short, and treat it as the source of truth for how the codebase is structured.

---

## 1. Project overview

We are building a small 2.5D point-and-click / grid-based horror game about hoarding and inherited clutter.

High-level fantasy:

* You inherit a hoarded house.
* You move on a fixed grid between rooms and viewpoints (north/east/south/west).
* Junk piles up over time under physics.
* You pick up junk, pack it into a Tetris-like bag, and then dump or otherwise dispose of it.
* Long-term, there will be sanity/pressure mechanics and more rooms, but the early code focuses on the core loop.

The game should always be in a "shippable slice" state: a small but playable experience that can be extended room-by-room and feature-by-feature.

---

## 2. Tech stack and repo structure

**Tech stack**

* Engine: Unity (3D, 2.5D presentation).
* Language: C#.
* Tests: standard .NET/Unity testing where possible, with most logic tests in the core.

**Top-level structure (planned)**

Inside of `/Assets`:

* `core/` – **pure game logic**, no references to Unity APIs.
* `engine/` – Unity-specific **adapters** and MonoBehaviours.
* (Assets, scenes, etc. live in the Unity project as usual.)

If you need Unity types (`MonoBehaviour`, `Transform`, `Rigidbody`, etc.), your code belongs in `engine/`, *not* in `core/`.

---

## 3. Core architecture

The core is intentionally engine-agnostic. Unity is treated as a renderer + input/physics provider.

### 3.1 Core loop

All game logic is driven through a single step function, owned by a **game coordinator** in `core/`:

```csharp
StepResult Step(
    GameState state,
    IReadOnlyList<PlayerInput> playerInputs,
    IReadOnlyList<Observation> observations,
    float dt
);
```

`Step`:

1. Updates `GameState` based on **observations** from the engine (e.g. physics).
2. Processes **player inputs**, possibly creating or updating activities.
3. Advances **activities** over time.
4. Runs other systems (e.g. junk spawning, sanity, win/loss checks).
5. Returns the new `GameState` plus a list of **effects** for the engine to apply.

### 3.2 Key nouns

All core systems should be expressed in terms of the following types.

#### GameState

`GameState` is the authoritative snapshot of the game world. It includes at least:

* Player state: current room, facing direction, etc.
* Junk state: IDs, room, last-known transform (position) per junk object.
* Activities: active multi-frame logical processes.
* Any other gameplay state (sanity, timers, etc.).

Only core code mutates `GameState`. Engine code *reads* it but never writes to it directly.

#### PlayerInput

A `PlayerInput` is a discrete intention from the player, already decoded from raw input (keyboard/mouse/controller).

Examples:

* `RotateLeft`, `RotateRight` (turn 90° left/right).
* `ClickJunk(junkId)`.
* `DumpBag`.

Unity code converts raw input events into `PlayerInput` values and passes them into `Step`. Tests can construct `PlayerInput` values directly.

#### Observation

An `Observation` is a summarized fact from the engine/physics about what happened in the world.

Examples:

* `JunkTransformUpdated(junkId, position)`.
* `DoorBlocked(doorId)` / `DoorUnblocked(doorId)`.

Observations are the *only* way raw physics/engine state influences the core. Keep them as high-level as possible. Continuous transforms may be mirrored for junk, but most other things should be summarized booleans/enums.

#### Activity

An `Activity` is a logical process that exists over time and affects rules about what is allowed.

Shape:

* `id`: unique activity ID.
* `kind`: e.g. `Rotation`, `UiOverlay`, `DumpBag`, etc.
* `startAt` / `endAt`: game-time timestamps or duration.
* `payload`: small, kind-specific data (e.g. rotation from-facing/to-facing).

Example activity kinds:

* `Rotation`: player is turning from one facing direction to another over 0.25s; while active, further rotate inputs are ignored.
* `UiOverlay`: a menu or start screen is up; while active, gameplay inputs are blocked.

Each activity kind has three logical hooks implemented in core:

* `onStart(state, activity) -> (state', effects[])`.
* `onTick(state, activity, dt) -> (state', effects[])`.
* `onEnd(state, activity) -> (state', effects[])`.

Internally, activities are represented as a tagged union (enum + payload), **not** as a polymorphic class hierarchy, to keep serialization and testing simple.

#### Effect

An `Effect` is a one-time instruction from the core to the engine.

Examples:

* `SpawnJunk(junkId, roomId, spawnHint)`.
* `DespawnJunk(junkId)`.
* `PlaySfx(name, position)`.
* `StartScreenShake(params)`.

Effects are produced by `Step` (often by activities or systems) and consumed by Unity adapter code. They do not live in `GameState` and are not fed back into the core.

---

## 4. Unity adapter (engine/)

The `engine/` folder contains all code that talks to Unity. Its responsibilities:

* Convert raw input (keyboard/mouse/controller/UI) into `PlayerInput` values.
* Convert Unity/physics callbacks into `Observation` values.
* Hold and update the current `GameState`, calling `Step` each frame.
* Apply `Effect`s by:

  * instantiating/destroying prefabs for junk.
  * updating camera orientation based on player/rotation activities.
  * playing sounds, triggering VFX, etc.

Unity code must **not** mutate `GameState` directly. All game logic changes should flow through `Step`.

When adding a feature:

1. Start in `core/`: extend `GameState` / `PlayerInput` / `Observation` / `Activity` / `Effect` as needed and implement the logic and tests.
2. Then update `engine/` to:

   * emit the new `PlayerInput`s or `Observation`s.
   * consume any new `Effect`s.

---

## 5. General guidelines for agents

* Prefer editing `core/` for gameplay logic. Only touch `engine/` when integrating with Unity APIs.
* Keep `GameState` and the core types small and explicit. Avoid leaking Unity types into `core/`.
* When adding new behavior that unfolds over time and affects rules, model it as an `Activity` rather than ad hoc booleans.
* Whenever you add new logic in `core/`, add or update unit tests to cover it.
* Be conservative about changing Unity scenes/prefabs automatically; prefer to generate or edit C# code and let a human adjust scenes as needed.

This AGENTS.md intentionally omits build commands, test commands, and detailed coding style. Assume standard C# / Unity patterns and look at existing code for conventions.
