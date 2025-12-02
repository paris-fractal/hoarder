using Hoarder.Core;
using UnityEngine;

namespace Hoarder.Engine {
  public sealed class CameraController : MonoBehaviour {

    private void LateUpdate() {
      if (GameSystem.Coordinator == null) {
        return;
      }

      var state = GameSystem.Coordinator.State;
      var rotateActivity = FindActiveRotatePlayerActivity(state);

      if (rotateActivity != null && rotateActivity.Payload is RotatePlayerActivityPayload payload) {
        ApplyRotation(state, payload, rotateActivity.StartAt, rotateActivity.Duration);
        return;
      }

      var targetYaw = FacingToYaw(state.Player.Facing);
      ApplyYaw(targetYaw);
    }

    private Activity FindActiveRotatePlayerActivity(GameState state) {
      foreach (var activity in state.Activities) {
        if (activity.Kind == ActivityKind.RotatePlayer) {
          return activity;
        }
      }

      return null;
    }

    private void ApplyRotation(
        GameState state,
        RotatePlayerActivityPayload payload,
        float startAt,
        float duration
    ) {
      var endAt = startAt + duration;
      var rawT = Mathf.InverseLerp(startAt, endAt, state.GameTime);
      var t = EaseInOutSine(rawT);

      var fromFacing = state.Player.Facing;
      var toFacing = payload.IsLeft
          ? fromFacing.RotateLeft()
          : fromFacing.RotateRight();

      var fromYaw = FacingToYaw(fromFacing);
      var toYaw = FacingToYaw(toFacing);
      var yaw = Mathf.LerpAngle(fromYaw, toYaw, t);

      ApplyYaw(yaw);
    }

    private void ApplyYaw(float yawDegrees) {
      var currentRotation = transform.rotation.eulerAngles;
      transform.rotation = Quaternion.Euler(
          currentRotation.x,
          yawDegrees,
          currentRotation.z
      );
    }

    private static float FacingToYaw(FacingDirection facing) =>
        facing switch {
          FacingDirection.North => 0f,
          FacingDirection.East => 90f,
          FacingDirection.South => 180f,
          FacingDirection.West => 270f,
          _ => 0f
        };

    private static float EaseInOutSine(float t) =>
        0.5f - 0.5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01(t));
  }
}
