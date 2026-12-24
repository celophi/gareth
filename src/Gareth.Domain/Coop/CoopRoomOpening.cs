namespace Gareth.Domain.Coop;

public sealed record CoopRoomOpening(long MasterQuestChapterId, CoopRoomSettings Settings, string PhotonRoomName)
{
    public string ApplicationVersion { get; init; } = string.Empty;

    public string AssetHash { get; init; } = string.Empty;
}
