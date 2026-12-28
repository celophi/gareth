namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestLotteryResultViewModel
{
    public required long LotteryRewardId { get; init; }

    public required int LotteryRewardType { get; init; }

    public required bool IsNewGained { get; init; }
}
