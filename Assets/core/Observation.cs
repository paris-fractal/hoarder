namespace Hoarder.Core
{
    public enum ObservationKind
    {
        None = 0
    }

    public abstract record ObservationPayload;

    public sealed record EmptyObservationPayload() : ObservationPayload;

    public record Observation(
        ObservationKind Kind,
        ObservationPayload Payload
    );
}
