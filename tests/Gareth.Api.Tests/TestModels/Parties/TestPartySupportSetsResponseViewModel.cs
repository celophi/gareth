using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartySupportSetsResponseViewModel
{
    public required int Code { get; init; }

    public required TestSupportPartyViewModel UpdatedSupportParty { get; init; }
}
