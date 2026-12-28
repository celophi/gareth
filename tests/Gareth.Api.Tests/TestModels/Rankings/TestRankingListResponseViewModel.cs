using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Rankings;

public sealed record TestRankingListResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestRankingScoreViewModel> RankingScores { get; init; }

    public required TestEventReportViewModel EventReport { get; init; }
}
