using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartyMultiSetsResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required IReadOnlyList<TestMultiPartyViewModel> MultiParties { get; init; }
}
