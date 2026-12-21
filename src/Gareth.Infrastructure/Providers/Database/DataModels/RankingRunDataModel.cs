namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record RankingRunDataModel
{
    public long MasterQuestEpisodeId { get; init; }

    public long MasterQuestChapterId { get; init; }

    public int TotalScore { get; init; }

    public int ScorePoint { get; init; }

    public int ClearBonusPoint { get; init; }

    public int TimeBonusPoint { get; init; }

    public int EnemyTotalDamage { get; init; }

    public int CharacterTotalDamage { get; init; }

    public int ClearTime { get; init; }

    public List<RankingSlotDataModel> Party { get; init; } = [];

    public long AchievedAt { get; init; }
}
