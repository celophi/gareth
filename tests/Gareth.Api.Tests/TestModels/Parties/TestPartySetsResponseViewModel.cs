using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartySetsResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UpdatedUserStatus { get; init; }

    public required IReadOnlyList<TestPartyViewModel> UpdatedParties { get; init; }
}
