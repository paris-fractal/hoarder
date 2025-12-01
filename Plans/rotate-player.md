# Plan: Rotate player via `RotatePlayerActivity` and camera controller

This plan introduces the first end-to-end feature using the core/activity model:

* Pressing **A** rotates the player 90° to the left over a short duration.
* Pressing **D** rotates the player 90° to the right over a short duration.
* The **core** tracks only discrete facing and an activity describing the rotation.
* The **engine** (Unity) reads that activity and interpolates the camera rotation with a smooth ease-in/ease-out curve.

This plan is fully specified at the conceptual level. Implement the described changes exactly, using existing types and conventions from `AGENTS.md` and the previous plans.

---

## 1. Core: model player facing and rotate-player activity

### 1.1 Add `FacingDirection` and player facing to `GameState`

Add a new enum to the core to represent discrete facing:

* `FacingDirection` with values: `North`, `East`, `South`, `West`.

Extend the core state so that the game tracks the player's facing direction:

* Introduce a `PlayerState` structure or record that contains at least:

  * `FacingDirection Facing`.
* Add a `Player` field of type `PlayerState` to `GameState`.
* Initialize `Player.Facing` to a sensible default (e.g. `FacingDirection.North`) in `GameState.CreateInitial()`.

### 1.2 Extend `ActivityKind` and payloads for rotate-player

Use the tagged-union pattern already established for activities.

* Add a new `ActivityKind` value: `RotatePlayer`.
* Define a payload type for this activity, e.g. `RotatePlayerActivityPayload`, with fields:

  * `FacingDirection From` – the facing direction at rotation start.
  * `FacingDirection To` – the facing direction at rotation end.
  * `float Duration` – length of the rotation in seconds (e.g. 0.25f).
* Ensure `RotatePlayerActivityPayload` derives from the common `ActivityPayload` base type.
* When creating an activity of kind `RotatePlayer`, always attach a `RotatePlayerActivityPayload` instance.

### 1.3 Define rotate-left / rotate-right input behavior in core

Assume the `PlayerInputKind` enum already contains `RotateLeft` and `RotateRight` members.

Extend the input handling logic in the core step path so that:

* When processing a `PlayerInput` with `Kind == RotateLeft`:

  * If there is **no active** `RotatePlayer` activity currently in `GameState.Activities`:

    * Determine the target facing direction by rotating the current `Player.Facing` 90° to the left (e.g. North → West → South → East → North).
    * Create a new `Activity` instance with:

      * `Kind = ActivityKind.RotatePlayer`.
      * `StartAt = GameState.GameTime`.
      * `EndAt = GameState.GameTime + Duration` (use the same `Duration` as stored in the payload).
      * `Payload = RotatePlayerActivityPayload` with `From = current Player.Facing`, `To = target`, `Duration` as chosen.
    * Add this activity to `GameState.Activities`.
  * If there **is** an active `RotatePlayer` activity, ignore the `RotateLeft` input.

* When processing a `PlayerInput` with `Kind == RotateRight`:

  * Apply the same logic, but compute the target facing by rotating 90° to the right (North → East → South → West → North).

Guarantees:

* At most one `RotatePlayer` activity is active at any time.
* No new rotation starts while a `RotatePlayer` activity is running.

### 1.4 Advance and complete `RotatePlayerActivity`

Extend the activity advancement logic in the core to support `RotatePlayer` activities.

During the "advance activities" phase of the step:

* Use the current `GameState.GameTime` to determine which activities have reached or passed their `EndAt` time.
* For any `Activity` with `Kind == RotatePlayer` whose `EndAt <= GameTime`:

  * Extract its `RotatePlayerActivityPayload` to get the `To` facing direction.
  * Set `Player.Facing` in `GameState` to `payload.To`.
  * Remove that activity from `GameState.Activities`.
* Do not emit any `Effect`s as part of this plan; the rotation effect is purely visual and handled on the engine side.

For `RotatePlayer` activities that have not yet reached `EndAt`, leave them active and unchanged in `GameState.Activities`.

---

## 2. Engine: camera controller reads rotate-player activity

Add a new camera controller script on the Unity side that:

* Reads the `GameCoordinator.State` each frame.
* Looks for an active `RotatePlayer` activity.
* Uses the activity and `GameState.GameTime` to compute the camera yaw.
* Applies an ease-in/ease-out interpolation over the rotation duration.

### 2.1 New file and class

Create a new script file under `engine/`, e.g. `CameraController.cs`.

In this file:

* Use the `Hoarder.Engine` namespace and include `using Hoarder.Core;` and `using UnityEngine;`.
* Define a `MonoBehaviour` class, `CameraController`, that:

  * Has a serialized reference to a `Transform` representing the camera rig to rotate (this may reuse the `_cameraRig` reference from `GameSystem` or be a separate serialized field on `CameraController`).
  * In `LateUpdate`, reads the current `GameCoordinator.State` via `GameSystem.Coordinator`.

### 2.2 Compute target yaw from facing

Define a deterministic mapping from `FacingDirection` to a yaw angle in degrees, for example:

* `North` → `0` degrees
* `East`  → `90` degrees
* `South` → `180` degrees
* `West`  → `270` degrees

The mapping must be consistent across the camera logic and any future systems that rely on direction.

### 2.3 Interpolate rotation based on `RotatePlayerActivity`

In `LateUpdate`, implement the following behavior:

1. Retrieve the current `GameState` from `GameSystem.Coordinator.State`.

2. Search `GameState.Activities` for an activity with `Kind == ActivityKind.RotatePlayer`.

3. If a `RotatePlayer` activity is found:

   * Read its `RotatePlayerActivityPayload` to obtain `From`, `To`, and `Duration`.
   * Use `GameState.GameTime`, `activity.StartAt`, and `activity.EndAt` to compute a raw interpolation factor `rawT` in `[0, 1]`.
   * Apply an ease-in/ease-out function to `rawT` to obtain `t`:

     * Use a smooth, deterministic easing such as a cubic smoothstep or sine ease-in/out.
     * Implement the easing explicitly (for example, `SmoothStep01` or `EaseInOutSine` using `Mathf`), without relying on an external tween library.
   * Convert `From` and `To` directions to angles using the mapping from section 2.2.
   * Interpolate the yaw angle between `fromAngle` and `toAngle` using `t`.
   * Apply the resulting yaw to the camera rig's rotation.

4. If **no** `RotatePlayer` activity is found:

   * Read `Player.Facing` from `GameState.Player`.
   * Convert it to a yaw angle using the mapping from section 2.2.
   * Set the camera rig's rotation to match that yaw exactly (snap to the nearest 90° direction).

The camera controller must not modify `GameState` or create any `PlayerInput`, `Observation`, `Activity`, or `Effect`. It is purely a visual adapter driven by core state.

### 2.4 Update order

Use `LateUpdate` for the camera controller so that it runs after `GameSystem.Update` has called `GameCoordinator.Step(dt)`, ensuring the camera always reflects the latest state for the current frame.

---

## 3. Input gating behavior

The rotation behavior must ensure that the player cannot start a new rotation while one is in progress.

This is enforced in the core by:

* Checking for an existing active `RotatePlayer` activity before starting a new one in the input handling logic.
* Ignoring `RotateLeft` / `RotateRight` inputs while a `RotatePlayer` activity is present.

No additional gating is required on the engine side; the engine simply forwards all A/D key presses as `PlayerInput` events, and the core decides whether to act on them.

---

## 4. Out-of-scope

This plan does **not** include:

* Any camera shake, zoom, or positional changes; only yaw rotation is handled.
* Any changes to junk spawning, sanity, or other gameplay systems.
* Any external tweening libraries; easing is implemented with basic `Mathf` functions.
* Any new `Effect` types or engine responses to `Effect`s.

Those can be added in later plans once the basic rotate-player loop is working end-to-end.
