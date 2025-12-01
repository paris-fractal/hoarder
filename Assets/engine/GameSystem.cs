using Hoarder.Core;
using UnityEngine;

namespace Hoarder.Engine {
  public sealed class GameSystem : MonoBehaviour {
    public static GameSystem Instance { get; private set; }

    public static GameCoordinator Coordinator => Instance._coordinator;

    [SerializeField] private GameObject _mainCamera;

    private GameCoordinator _coordinator;

    private void Awake() {
      if (Instance != null && Instance != this) {
        Debug.LogError("Multiple GameSystem instances detected. Destroying duplicate.");
        Destroy(this.gameObject);
        return;
      }

      Instance = this;

      var initialState = GameState.CreateInitial();
      _coordinator = new GameCoordinator(initialState);
    }

    private void Update() {
      if (_coordinator == null) {
        return;
      }

      float dt = Time.deltaTime;

      var effects = _coordinator.Step(dt);
      _ = effects;
    }
  }
}
