using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Lotteries;

internal static class LotteryRoll
{
    public static IReadOnlyList<LotteryRewardMasterInfo> Draw(
        LotteryMasterInfo lottery, IMasterDataProvider masterDataProvider, IRandomProvider randomProvider)
    {
        var rateGroups = masterDataProvider.RateGroupsOf(lottery.MasterLotteryRateGroupId);

        if (rateGroups.Count == 0)
        {
            throw new GameException(GameErrorType.LotteryNotFound, $"Lottery {lottery.MasterLotteryId} has no rate group rows.");
        }

        return
        [
            .. Enumerable.Range(0, lottery.RewardCount)
                .Select(_ => PickReward(randomProvider.PickWeighted(rateGroups, group => group.Rate)!, masterDataProvider, randomProvider)),
        ];
    }

    private static LotteryRewardMasterInfo PickReward(
        LotteryRateGroup rateGroup, IMasterDataProvider masterDataProvider, IRandomProvider randomProvider)
    {
        var rewards = masterDataProvider.RewardsOf(rateGroup.MasterLotteryRewardGroupId);

        if (rewards.Count == 0)
        {
            throw new GameException(
                GameErrorType.LotteryNotFound,
                $"Reward group {rateGroup.MasterLotteryRewardGroupId} has no reward rows.");
        }

        return randomProvider.Pick(rewards);
    }
}
