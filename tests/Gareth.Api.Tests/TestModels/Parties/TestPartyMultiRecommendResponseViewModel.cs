using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartyMultiRecommendResponseViewModel
{
    public required int Code { get; init; }

    public required TestMultiPartyViewModel MultiParty { get; init; }
}
