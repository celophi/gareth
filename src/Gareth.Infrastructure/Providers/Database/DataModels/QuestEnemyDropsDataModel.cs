namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record QuestEnemyDropsDataModel
{
    public long EnemyId { get; init; }

    public List<long> MasterQuestDropIds { get; init; } = [];
}
