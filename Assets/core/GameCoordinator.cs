using System;
using System.Collections.Generic;
using System.Linq;

namespace Hoarder.Core {
  public sealed class GameCoordinator {
    private const float RotatePlayerDurationSeconds = 0.25f;

    private readonly List<PlayerInput> _pendingInputs = new();
    private readonly List<Observation> _pendingObservations = new();
    private readonly List<Effect> _effectsBuffer = new();

    public GameState State { get; private set; }

    public GameCoordinator(GameState initialState) {
      State = initialState ?? throw new ArgumentNullException(nameof(initialState));
    }

    public void AddInput(PlayerInput input) {
      if (input == null) throw new ArgumentNullException(nameof(input));

      _pendingInputs.Add(input);
    }

    public void AddObservation(Observation observation) {
      if (observation == null) throw new ArgumentNullException(nameof(observation));

      _pendingObservations.Add(observation);
    }

    public IReadOnlyList<Effect> Step(float dt) {
      var inputs = new List<PlayerInput>(_pendingInputs);
      var observations = new List<Observation>(_pendingObservations);

      _pendingInputs.Clear();
      _pendingObservations.Clear();
      _effectsBuffer.Clear();

      var (newState, effects) = StepInternal(State, inputs, observations, dt);
      State = newState;
      return effects;
    }

    private (GameState NewState, List<Effect> Effects) StepInternal(
        GameState state,
        IReadOnlyList<PlayerInput> inputs,
        IReadOnlyList<Observation> observations,
        float dt
    ) {
      var updatedState = state with { GameTime = state.GameTime + dt };

      updatedState = ApplyObservations(updatedState, observations);
      updatedState = ApplyInputs(updatedState, inputs);
      updatedState = AdvanceActivities(updatedState, dt, _effectsBuffer);
      updatedState = RunSystems(updatedState, dt, _effectsBuffer);

      return (updatedState, _effectsBuffer);
    }

    private static GameState ApplyObservations(
        GameState state,
        IReadOnlyList<Observation> observations
    ) {
      _ = observations;
      return state;
    }

    private static GameState ApplyInputs(
        GameState state,
        IReadOnlyList<PlayerInput> inputs
    ) {
      var updatedState = state;

      foreach (var input in inputs) {
        switch (input.Kind) {
          case PlayerInputKind.RotateLeft:
            updatedState = TryStartRotatePlayer(updatedState, isLeft: true);
            break;
          case PlayerInputKind.RotateRight:
            updatedState = TryStartRotatePlayer(updatedState, isLeft: false);
            break;
        }
      }

      return updatedState;
    }

    private static GameState AdvanceActivities(
        GameState state,
        float dt,
        List<Effect> effects
    ) {
      _ = dt;
      _ = effects;

      if (state.Activities.Count == 0) {
        return state;
      }

      var updatedState = state;
      var activeActivities = new List<Activity>(state.Activities.Count);
      foreach (var activity in state.Activities) {
        if (activity.StartAt + activity.Duration > state.GameTime) {
          activeActivities.Add(activity);
          continue;
        }

        switch (activity.Kind) {
          case ActivityKind.RotatePlayer:
            if (activity.Payload is RotatePlayerActivityPayload payload) {
              var facing = updatedState.Player.Facing;
              var nextFacing = payload.IsLeft
                  ? facing.RotateLeft()
                  : facing.RotateRight();
              updatedState = updatedState with {
                Player = updatedState.Player with { Facing = nextFacing }
              };
            }
            break;
        }
      }

      if (activeActivities.Count == updatedState.Activities.Count) {
        return updatedState;
      }

      return updatedState with { Activities = activeActivities };
    }

    private static GameState RunSystems(
        GameState state,
        float dt,
        List<Effect> effects
    ) {
      _ = dt;
      _ = effects;
      return state;
    }

    private static GameState TryStartRotatePlayer(
        GameState state,
        bool isLeft
    ) {
      if (HasActiveRotatePlayer(state)) {
        return state;
      }

      var payload = new RotatePlayerActivityPayload(
          IsLeft: isLeft
      );

      var activity = new Activity(
          Id: Guid.NewGuid(),
          Kind: ActivityKind.RotatePlayer,
          StartAt: state.GameTime,
          Duration: RotatePlayerDurationSeconds,
          Payload: payload
      );

      var nextActivities = new List<Activity>(state.Activities) { activity };

      return state with { Activities = nextActivities };
    }

    private static bool HasActiveRotatePlayer(GameState state) =>
        state.Activities.Any(activity =>
            activity.Kind == ActivityKind.RotatePlayer &&
            activity.StartAt + activity.Duration > state.GameTime
        );
  }
}
