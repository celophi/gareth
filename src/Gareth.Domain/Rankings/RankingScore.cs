using Gareth.Domain.Providers.MasterData;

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

    public RankingScore BoundedBy(RankingScoreMasterInfo? limits)
    {
        var enemyDamage = Math.Max(EnemyTotalDamage, 0);
        var damageRatio = limits is null ? (int?)null : Math.Max(limits.EnemyDamageRatio, limits.PlayerDamageRatio);
        var scorePoint = AtMost(Math.Max(ScorePoint, 0), damageRatio is { } ratio ? (long)enemyDamage * ratio / RankingScoreMasterInfo.RatioScale : null);
        var clearBonusPoint = AtMost(Math.Max(ClearBonusPoint, 0), limits?.ClearBonus);
        var timeBonusPoint = AtMost(Math.Max(TimeBonusPoint, 0), limits?.TimeBonus);
        var totalScore = AtMost(Math.Max(TotalScore, 0), limits is null ? null : (long)scorePoint + clearBonusPoint + timeBonusPoint);

        return new RankingScore(totalScore, scorePoint, clearBonusPoint, timeBonusPoint, enemyDamage, Math.Max(CharacterTotalDamage, 0));
    }

    private static int AtMost(int value, long? limit) => limit is { } most && value > most ? (int)most : value;
}
