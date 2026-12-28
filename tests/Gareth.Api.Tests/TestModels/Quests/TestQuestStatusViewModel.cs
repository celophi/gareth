namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestStatusViewModel
{
    public required long MasterQuestChapterId { get; init; }

    public required long MasterQuestEpisodeId { get; init; }

    public required int PartyId { get; init; }

    public required IReadOnlyList<long> BoostItemIds { get; init; }

    public required int ContinueCount { get; init; }

    public required IReadOnlyList<TestQuestEnemyViewModel> Enemies { get; init; }

    public required IReadOnlyList<TestQuestFriendSupporterViewModel> FriendSupporters { get; init; }

    public required string QuestMultiRoomId { get; init; }

    public required string AssetHash { get; init; }
}
