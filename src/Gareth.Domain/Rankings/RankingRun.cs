namespace Gareth.Domain.Rankings;

public sealed record RankingRun(
    long MasterQuestEpisodeId,
    long MasterQuestChapterId,
    RankingScore Score,
    int ClearTime,
    IReadOnlyList<RankingSlot> Party,
    DateTimeOffset AchievedAt)
{
    public bool Beats(RankingRun? other) => other is null || Score.TotalScore > other.Score.TotalScore;
}
