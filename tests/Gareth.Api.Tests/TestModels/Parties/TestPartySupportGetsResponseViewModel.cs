using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartySupportGetsResponseViewModel
{
    public required int Code { get; init; }

    public required TestSupportPartyViewModel SupportParty { get; init; }
}
