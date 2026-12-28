using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartyGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestPartyViewModel> Parties { get; init; }
}
