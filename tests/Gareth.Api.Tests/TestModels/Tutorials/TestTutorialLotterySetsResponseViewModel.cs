using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Tutorials;

public sealed record TestTutorialLotterySetsResponseViewModel
{
    public required int Code { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
