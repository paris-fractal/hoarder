namespace Hoarder.Core {
  public enum EffectKind {
    None = 0
  }

  public abstract record EffectPayload;

  public sealed record EmptyEffectPayload() : EffectPayload;

  public sealed record Effect(
      EffectKind Kind,
      EffectPayload Payload
  );
}
