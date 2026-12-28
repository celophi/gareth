namespace Gareth.Api.Tests.TestModels.Coop;

public sealed record TestQuestMultiRoomViewModel
{
    public required string QuestMultiRoomId { get; init; }

    public required int Number { get; init; }

    public required long MasterQuestChapterId { get; init; }

    public required int Status { get; init; }

    public required bool NeedsNumber { get; init; }

    public required int MinCharacterLevel { get; init; }

    public required bool IsCleared { get; init; }

    public required bool CanAutoPlay { get; init; }

    public required string Message { get; init; }

    public required string ApplicationVersion { get; init; }

    public required string AssetHash { get; init; }

    public required TestQuestMultiRoomHostUserViewModel HostUser { get; init; }

    public required IReadOnlyList<TestQuestMultiRoomGuestUserViewModel> GuestUsers { get; init; }

    public required IReadOnlyList<long> KickUserIds { get; init; }

    public required int MaxUserCount { get; init; }

    public required TestPhotonConfigViewModel PhotonConfig { get; init; }

    public required string PhotonRoomName { get; init; }

    public required string? StartHostUser { get; init; }

    public required long OpenedAt { get; init; }

    public required long PlayedAt { get; init; }
}
