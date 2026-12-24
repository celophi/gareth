namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record CoopRoomDataModel
{
    public string Id { get; init; } = string.Empty;

    public int Number { get; init; }

    public long MasterQuestChapterId { get; init; }

    public int Status { get; init; }

    public bool NeedsNumber { get; init; }

    public int MinCharacterLevel { get; init; }

    public bool IsCleared { get; init; }

    public bool CanAutoPlay { get; init; }

    public string Message { get; init; } = string.Empty;

    public CoopRoomHostDataModel Host { get; init; } = new();

    public List<CoopRoomGuestDataModel> Guests { get; init; } = [];

    public List<long> Kicked { get; init; } = [];

    public int MaxUserCount { get; init; }

    public string PhotonRoomName { get; init; } = string.Empty;

    public string StartHostUser { get; init; } = string.Empty;

    public string ApplicationVersion { get; init; } = string.Empty;

    public string AssetHash { get; init; } = string.Empty;

    public long OpenedAt { get; init; }

    public long? PlayedAt { get; init; }

    public long CheckedInAt { get; init; }
}
