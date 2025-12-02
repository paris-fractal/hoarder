namespace Hoarder.Core {
  public enum FacingDirection {
    North = 0,
    East = 1,
    South = 2,
    West = 3
  }

  public static class ExtensionFunctions {

    public static FacingDirection RotateLeft(this FacingDirection facing) =>
        facing switch {
          FacingDirection.North => FacingDirection.West,
          FacingDirection.West => FacingDirection.South,
          FacingDirection.South => FacingDirection.East,
          FacingDirection.East => FacingDirection.North,
          _ => facing
        };

    public static FacingDirection RotateRight(this FacingDirection facing) =>
        facing switch {
          FacingDirection.North => FacingDirection.East,
          FacingDirection.East => FacingDirection.South,
          FacingDirection.South => FacingDirection.West,
          FacingDirection.West => FacingDirection.North,
          _ => facing
        };
  }

  public sealed record PlayerState(FacingDirection Facing) {
    public static PlayerState CreateInitial() =>
        new PlayerState(FacingDirection.North);
  }
}
