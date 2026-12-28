using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestLinkLevelReceiveResponseViewModel
{
    public required int Code { get; init; }

    public required TestLinkLevelViewModel? LinkLevel { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
