using Gareth.Domain.Rankings;

namespace Gareth.Application.Rankings;

public sealed record RankingStanding(
    bool IsHighScoreUpdated,
    int Rank,
    int BeforeRank,
    RankingEntry? Own,
    IReadOnlyList<RankingEntry> Around);
