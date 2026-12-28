using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserUpdateResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required IReadOnlyList<TestPartyViewModel> Parties { get; init; }

    public required IReadOnlyList<TestMultiPartyViewModel> MultiParties { get; init; }

    public required IReadOnlyList<TestSupportPartyViewModel> SupportParties { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
