namespace Gareth.Domain.Providers.MasterData;

public sealed record RankingScoreMasterInfo(
    long MasterQuestChapterId,
    int ClearBonus,
    int TimeBonus,
    int MaxTime,
    int EnemyDamageRatio,
    int PlayerDamageRatio)
{
    public const int RatioScale = 10000;
}
