# Plan: `GameSystem` and `InputSystem` (engine layer)

This plan introduces the first Unity-side adapter scripts that connect the engine to the core logic:

* `engine/GameSystem.cs` – a `MonoBehaviour` that owns a singleton `GameCoordinator` and runs the main update loop.
* `engine/InputSystem.cs` – a `MonoBehaviour` that listens for keyboard input (A/D) and enqueues `PlayerInput` values into the `GameCoordinator` via `GameSystem`.

This plan assumes the core types and `GameCoordinator` have been implemented according to the `GameCoordinator` plan under the `Hoarder.Core` namespace.

This plan is fully specified. Do not improvise beyond what is written here.

---

## 1. File locations and namespaces

**New files:**

* `engine/GameSystem.cs`
* `engine/InputSystem.cs`

**Namespaces:**

* `GameSystem` and `InputSystem` must be in a namespace such as `Hoarder.Engine`.
* Both files must include a `using Hoarder.Core;` directive to reference the core types.
* They must also include `using UnityEngine;`.

Example namespace header:

```csharp
using Hoarder.Core;
using UnityEngine;

namespace Hoarder.Engine {
    // types here
}
```

---

## 2. `GameSystem` specification

`GameSystem` is a `MonoBehaviour` that:

* Exposes engine references to the Unity editor.
* Creates and owns a single `GameCoordinator` instance.
* Exposes a static singleton reference so other engine scripts can access the `GameCoordinator`.
* Calls `GameCoordinator.Step(dt)` once per frame.

### 2.1 Class declaration and fields

Define a public `MonoBehaviour` class `GameSystem` with the following members:

```csharp
public sealed class GameSystem : MonoBehaviour {
    // Singleton instance of GameSystem (for engine-side access)
    public static GameSystem Instance { get; private set; }

    // Singleton coordinator for the game logic
    public static GameCoordinator Coordinator => Instance._coordinator;

    // Serialized references (wired in the Unity editor)
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private Transform _cameraRig;

    // Internal coordinator instance
    private GameCoordinator _coordinator;
}
```

Requirements:

* `_mainCamera` and `_cameraRig` must be exposed as `[SerializeField]` private fields so they can be assigned in the Unity editor.
* For this plan, `GameSystem` does not use `_mainCamera` or `_cameraRig` logic yet; it only stores them for future use.

### 2.2 Singleton initialization

Implement the singleton pattern in `Awake`:

```csharp
private void Awake() {
    if (Instance != null && Instance != this) {
        Debug.LogError("Multiple GameSystem instances detected. Destroying duplicate.");
        Destroy(this.gameObject);
        return;
    }

    Instance = this;

    // Create initial game state and coordinator
    var initialState = GameState.CreateInitial();
    _coordinator = new GameCoordinator(initialState);
}
```

Requirements:

* If another `GameSystem` already exists, the new one must log an error and destroy its own `GameObject` to maintain a single instance.
* After `Awake` completes on the surviving instance, `Instance` must not be `null`, and `_coordinator` must be initialized.

### 2.3 Per-frame update loop

Implement `Update` to drive the core step:

```csharp
private void Update() {
    if (_coordinator == null) {
        return;
    }

    float dt = Time.deltaTime;

    // Run one core step and get effects (ignored for now)
    var effects = _coordinator.Step(dt);

    // This plan does not apply effects yet.
}
```

Requirements:

* `Update` must call `_coordinator.Step(dt)` once per frame, using `Time.deltaTime` as `dt`.
* The returned `effects` list must be captured, but **no effects are applied in this plan**.

### 2.4 Public accessors

Besides the static properties shown above, no additional public API is required in this plan.

* `GameSystem.Instance` must always reflect the live singleton.
* `GameSystem.Coordinator` must return the `_coordinator` instance created in `Awake`.

---

## 3. `InputSystem` specification

`InputSystem` is a `MonoBehaviour` that lives as a child (or otherwise in the same scene) as `GameSystem`. It:

* Listens to keyboard input each frame.
* Converts specific keys (A and D) into `PlayerInput` values.
* Enqueues those inputs into the `GameCoordinator` via `GameSystem.Coordinator.AddInput(...)`.

### 3.1 Class declaration

Define a public `MonoBehaviour` class `InputSystem` in the `Hoarder.Engine` namespace:

```csharp
public sealed class InputSystem : MonoBehaviour {
    private GameSystem _gameSystem;
}
```

### 3.2 Initialization

In `Awake`, locate the `GameSystem` instance:

```csharp
private void Awake() {
    // Prefer the singleton instance.
    if (GameSystem.Instance != null) {
        _gameSystem = GameSystem.Instance;
    } else {
        // Fallback: try to find in parents
        _gameSystem = GetComponentInParent<GameSystem>();
        if (_gameSystem == null) {
            Debug.LogError("InputSystem could not find a GameSystem instance.");
        }
    }
}
```

Requirements:

* After `Awake`, `_gameSystem` must reference a valid `GameSystem` when one exists in the scene.
* If no `GameSystem` is found, log an error.

### 3.3 Handling keyboard input

Implement `Update` to listen for A/D key presses:

```csharp
private void Update() {
    if (_gameSystem == null || GameSystem.Coordinator == null) {
        return;
    }

    if (Input.GetKeyDown(KeyCode.A)) {
        EnqueueRotateLeft();
    }

    if (Input.GetKeyDown(KeyCode.D)) {
        EnqueueRotateRight();
    }
}
```

Define two private helper methods to construct and enqueue the appropriate `PlayerInput` values:

```csharp
private void EnqueueRotateLeft() {
    var input = new PlayerInput(
        PlayerInputKind.RotateLeft,
        new EmptyPlayerInputPayload()
    );

    GameSystem.Coordinator.AddInput(input);
}

private void EnqueueRotateRight() {
    var input = new PlayerInput(
        PlayerInputKind.RotateRight,
        new EmptyPlayerInputPayload()
    );

    GameSystem.Coordinator.AddInput(input);
}
```

Requirements:

* `EnqueueRotateLeft` must always create a `PlayerInput` with:

  * `Kind = PlayerInputKind.RotateLeft`.
  * `Payload = new EmptyPlayerInputPayload()`.
* `EnqueueRotateRight` must always create a `PlayerInput` with:

  * `Kind = PlayerInputKind.RotateRight`.
  * `Payload = new EmptyPlayerInputPayload()`.
* `InputSystem.Update` must **not** perform any game logic directly; it must only forward inputs to the coordinator via `AddInput`.

---

## 4. Scene wiring expectations

This plan assumes the following when wiring up the Unity scene:

* A `GameSystem` component is attached to a `GameObject` in the scene (e.g. `GameSystemRoot`).
* `_mainCamera` and `_cameraRig` on `GameSystem` are assigned via the inspector.
* An `InputSystem` component is attached to a `GameObject` in the same scene. It may be a child of the `GameSystem` object, but this is not enforced by code.

No additional behavior or components are required for this plan.

---

## 5. Out-of-scope

This plan intentionally does **not** implement:

* Any use of `_mainCamera` or `_cameraRig` beyond storing references.
* Any effect handling or visual changes in response to `Effect`s returned by `GameCoordinator.Step`.
* Any other input besides `KeyCode.A` and `KeyCode.D`.
* Any Unity UI, physics, or camera movement.

Those will be introduced in later plans.
