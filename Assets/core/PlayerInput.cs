namespace Hoarder.Core
{
    public enum PlayerInputKind
    {
        None = 0,
        RotateLeft = 1,
        RotateRight = 2
    }

    public abstract record PlayerInputPayload;

    public sealed record EmptyPlayerInputPayload() : PlayerInputPayload;

    public sealed record PlayerInput(
        PlayerInputKind Kind,
        PlayerInputPayload Payload
    );
}
