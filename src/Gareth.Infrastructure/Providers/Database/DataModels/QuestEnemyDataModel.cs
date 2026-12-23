namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record QuestEnemyDataModel
{
    public long EnemyId { get; init; }

    public long MasterEnemyId { get; init; }

    public long MasterQuestDropGroupId { get; init; }

    public bool IsRandom { get; init; }

    public int AppearCount { get; init; }
}
