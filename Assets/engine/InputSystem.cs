using Hoarder.Core;
using UnityEngine;

namespace Hoarder.Engine {
  public sealed class InputSystem : MonoBehaviour {
    private void Update() {

      if (Input.GetKeyDown(KeyCode.A)) {
        EnqueueRotateLeft();
      }

      if (Input.GetKeyDown(KeyCode.D)) {
        EnqueueRotateRight();
      }
    }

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
  }
}
