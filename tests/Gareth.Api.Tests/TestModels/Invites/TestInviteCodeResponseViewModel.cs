using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Invites;

public sealed record TestInviteCodeResponseViewModel
{
    public required int Code { get; init; }

    public required string InviteCode { get; init; }

    public required IReadOnlyList<TestInviteViewModel> Invites { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
