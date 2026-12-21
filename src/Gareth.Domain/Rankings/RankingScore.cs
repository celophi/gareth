namespace Gareth.Domain.Rankings;

public sealed record RankingScore(
    int TotalScore,
    int ScorePoint,
    int ClearBonusPoint,
    int TimeBonusPoint,
    int EnemyTotalDamage,
    int CharacterTotalDamage)
{
    public static RankingScore None { get; } = new(0, 0, 0, 0, 0, 0);
}
