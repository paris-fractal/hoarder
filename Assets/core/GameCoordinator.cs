using System;
using System.Collections.Generic;

namespace Hoarder.Core {
  public sealed class GameCoordinator {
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
      _ = inputs;
      return state;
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

      var activeActivities = new List<Activity>(state.Activities.Count);
      foreach (var activity in state.Activities) {
        if (activity.EndAt > state.GameTime) {
          activeActivities.Add(activity);
        }
      }

      if (activeActivities.Count == state.Activities.Count) {
        return state;
      }

      return state with { Activities = activeActivities };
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
  }
}
