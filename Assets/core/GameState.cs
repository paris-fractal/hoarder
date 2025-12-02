using System;
using System.Collections.Generic;

namespace Hoarder.Core {
  public sealed record GameState(
      float GameTime,
      PlayerState Player,
      IReadOnlyList<Activity> Activities
  ) {
    public static GameState CreateInitial() =>
        new GameState(
            GameTime: 0f,
            Player: PlayerState.CreateInitial(),
            Activities: Array.Empty<Activity>()
        );
  }
}
