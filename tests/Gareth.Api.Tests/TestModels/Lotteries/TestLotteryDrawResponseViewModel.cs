using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Lotteries;

public sealed record TestLotteryDrawResponseViewModel
{
    public required int Code { get; init; }

    public required TestLotteryViewModel Lottery { get; init; }

    public required IReadOnlyList<TestLotteryResultViewModel> LotteryResults { get; init; }

    public required TestRewardViewModel Reward { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }

    public required long MasterOgcLotteryBonusId { get; init; }

    public required IReadOnlyList<TestGemViewModel> Gems { get; init; }

    public required IReadOnlyList<TestItemViewModel> Items { get; init; }
}
