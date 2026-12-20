namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record QuestBattleDataModel
{
    public long MasterQuestChapterId { get; init; }

    public List<QuestEnemyDropsDataModel> Enemies { get; init; } = [];

    public int ContinueCount { get; init; }
}
