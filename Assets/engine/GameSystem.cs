using Hoarder.Core;
using UnityEngine;

namespace Hoarder.Engine {
  public sealed class GameSystem : MonoBehaviour {

    private static GameCoordinator _coordinator;
    public static GameCoordinator Coordinator {
      get {
        if (_coordinator == null) {
          var initialState = GameState.CreateInitial();
          _coordinator = new GameCoordinator(initialState);
        }
        return _coordinator;
      }
    }

    [SerializeField] private GameObject _mainCamera;

    private void Update() {

      float dt = Time.deltaTime;

      var effects = Coordinator.Step(dt);
      _ = effects;
    }
  }
}
