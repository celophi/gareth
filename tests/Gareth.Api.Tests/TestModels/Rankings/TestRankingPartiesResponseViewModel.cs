using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Rankings;

public sealed record TestRankingPartiesResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestRankingPartyViewModel> RankingParties { get; init; }
}
