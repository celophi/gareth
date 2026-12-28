using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestLinkLevelReceiveAllResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestLinkLevelViewModel> LinkLevels { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
