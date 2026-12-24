namespace Gareth.Domain.Coop;

public sealed record CoopRoomSettings(bool NeedsNumber, int MinCharacterLevel, bool IsCleared, bool CanAutoPlay, string Message)
{
    public const int LongestMessage = 100;

    public CoopRoomSettings Tidied() => this with
    {
        MinCharacterLevel = Math.Max(0, MinCharacterLevel),
        Message = Message.Length > LongestMessage ? Message[..LongestMessage] : Message,
    };
}
