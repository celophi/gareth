using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Rankings;

namespace Gareth.Api.Quests;

public sealed record QuestFinishRankingStructViewModel(
    bool IsHighScoreUpdated = false,
    int Rank = 0,
    int BeforeRank = 0,
    RankingScoreStructViewModel? RankingScore = null,
    IReadOnlyList<RankingScoreStructViewModel>? AroundRankingScores = null)
{
    public IReadOnlyList<RankingScoreStructViewModel> AroundRankingScores { get; init; } = AroundRankingScores ?? [];

    public static QuestFinishRankingStructViewModel From(RankingStanding? standing) =>
        standing is null
            ? new()
            : new(
                standing.IsHighScoreUpdated,
                standing.Rank,
                standing.BeforeRank,
                standing.Own is { } own ? RankingScoreStructViewModel.From(own) : null,
                [.. standing.Around.Select(RankingScoreStructViewModel.From)]);
}
