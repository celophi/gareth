using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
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

        var replacedRateGroups = lottery.ReplaceRateGroupStep > 0 ? masterDataProvider.RateGroupsOf(lottery.ReplaceRateGroupId) : [];

        return
        [
            .. Enumerable.Range(1, lottery.RewardCount)
                .Select(number => number == lottery.ReplaceRateGroupStep && replacedRateGroups.Count > 0 ? replacedRateGroups : rateGroups)
                .Select(groups => PickReward(randomProvider.PickWeighted(groups, group => group.Rate)!, masterDataProvider, randomProvider)),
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
