namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record QuestBattleDataModel
{
    public long MasterQuestChapterId { get; init; }

    public List<QuestEnemyDropsDataModel> Enemies { get; init; } = [];

    public int ContinueCount { get; init; }

    public int PartyId { get; init; }

    public List<long> BoostItemIds { get; init; } = [];

    public List<QuestEnemyDataModel> Roster { get; init; } = [];

    public List<QuestHelperDataModel> Helpers { get; init; } = [];

    public string? CoopRoomId { get; init; }
}
