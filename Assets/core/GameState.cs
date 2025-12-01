using System;
using System.Collections.Generic;

namespace Hoarder.Core {
  public sealed record GameState(
      float GameTime,
      IReadOnlyList<Activity> Activities
  ) {
    public static GameState CreateInitial() =>
        new GameState(
            GameTime: 0f,
            Activities: Array.Empty<Activity>()
        );
  }
}
