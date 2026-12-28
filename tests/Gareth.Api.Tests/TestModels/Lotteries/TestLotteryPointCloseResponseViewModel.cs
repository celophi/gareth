using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Lotteries;

public sealed record TestLotteryPointCloseResponseViewModel
{
    public required int Code { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
