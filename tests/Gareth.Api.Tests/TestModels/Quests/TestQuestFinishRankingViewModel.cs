using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestFinishRankingViewModel
{
    public required bool IsHighScoreUpdated { get; init; }

    public required int Rank { get; init; }

    public required int BeforeRank { get; init; }

    public required TestRankingScoreViewModel? RankingScore { get; init; }

    public required IReadOnlyList<TestRankingScoreViewModel> AroundRankingScores { get; init; }
}
