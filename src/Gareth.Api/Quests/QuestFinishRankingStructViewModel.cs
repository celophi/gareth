namespace Gareth.Api.Quests;

public sealed record QuestFinishRankingStructViewModel(
    bool IsHighScoreUpdated = false,
    int Rank = 0,
    int BeforeRank = 0,
    RankingScoreStructViewModel? RankingScore = null,
    IReadOnlyList<RankingScoreStructViewModel>? AroundRankingScores = null)
{
    public IReadOnlyList<RankingScoreStructViewModel> AroundRankingScores { get; init; } = AroundRankingScores ?? [];
}
