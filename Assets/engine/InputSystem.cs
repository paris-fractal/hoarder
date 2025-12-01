using Hoarder.Core;
using UnityEngine;

namespace Hoarder.Engine {
  public sealed class InputSystem : MonoBehaviour {
    private GameSystem _gameSystem;

    private void Awake() {
      if (GameSystem.Instance != null) {
        _gameSystem = GameSystem.Instance;
      } else {
        _gameSystem = GetComponentInParent<GameSystem>();
        if (_gameSystem == null) {
          Debug.LogError("InputSystem could not find a GameSystem instance.");
        }
      }
    }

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
