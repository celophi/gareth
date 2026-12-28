using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Rankings;

public sealed record TestRankingPartyRecommendResponseViewModel
{
    public required int Code { get; init; }

    public required TestRankingPartyViewModel RankingParty { get; init; }
}
