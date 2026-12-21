using Gareth.Domain.Rankings;

namespace Gareth.Api.Quests;

public sealed record RankingScoreDetailViewModel(
    int? TotalScore,
    int? ScorePoint,
    int? ClearBonusPoint,
    int? TimeBonusPoint,
    int? EnemyTotalDamage,
    int? CharacterTotalDamage)
{
    public RankingScore ToRankingScore() => new(
        TotalScore ?? 0, ScorePoint ?? 0, ClearBonusPoint ?? 0, TimeBonusPoint ?? 0, EnemyTotalDamage ?? 0, CharacterTotalDamage ?? 0);
}
