using Gareth.Domain.Rankings;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RankingScoreStructViewModel(
    int Rank = 0,
    long MasterQuestEpisodeId = 0,
    long MasterQuestChapterId = 0,
    int GroupId = 0,
    int TotalScore = 0,
    int ScorePoint = 0,
    int ClearBonusPoint = 0,
    int TimeBonusPoint = 0,
    int EnemyTotalDamage = 0,
    int CharacterTotalDamage = 0,
    int ClearTime = 0,
    RankingScorePartyStructViewModel? Party = null,
    UserProfileStructViewModel? UserProfile = null)
{
    public const int SingleGroupId = 1;

    public static RankingScoreStructViewModel From(RankingEntry entry)
    {
        var run = entry.Entrant.Run;

        return new(
            entry.Rank,
            run.MasterQuestEpisodeId,
            run.MasterQuestChapterId,
            SingleGroupId,
            run.Score.TotalScore,
            run.Score.ScorePoint,
            run.Score.ClearBonusPoint,
            run.Score.TimeBonusPoint,
            run.Score.EnemyTotalDamage,
            run.Score.CharacterTotalDamage,
            run.ClearTime,
            RankingScorePartyStructViewModel.From(run.Party),
            UserProfileStructViewModel.From(entry.Entrant));
    }
}
