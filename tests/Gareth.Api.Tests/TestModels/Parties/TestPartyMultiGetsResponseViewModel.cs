using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartyMultiGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestMultiPartyViewModel> MultiParties { get; init; }
}
