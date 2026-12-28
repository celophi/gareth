using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Invites;

public sealed record TestInviteRegisterResponseViewModel
{
    public required int Code { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
