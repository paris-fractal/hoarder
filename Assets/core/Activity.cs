using System;

namespace Hoarder.Core {
  public enum ActivityKind {
    None = 0,
    RotatePlayer = 1
  }

  public abstract record ActivityPayload;

  public sealed record EmptyActivityPayload() : ActivityPayload;

  public sealed record RotatePlayerActivityPayload(
      bool IsLeft
  ) : ActivityPayload;

  public sealed record Activity(
      Guid Id,
      ActivityKind Kind,
      float StartAt,
      float Duration,
      ActivityPayload Payload
  );
}
