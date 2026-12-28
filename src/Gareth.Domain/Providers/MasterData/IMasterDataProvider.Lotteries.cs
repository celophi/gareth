namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    LotteryMasterInfo? FindLottery(long masterLotteryId);

    IReadOnlyList<LotteryRateGroup> RateGroupsOf(long masterLotteryRateGroupId);

    IReadOnlyList<LotteryRewardMasterInfo> RewardsOf(long masterLotteryRewardGroupId);

    IReadOnlyList<LotteryStepMasterInfo> LotteryStepsOf(long masterLotteryId);

    LotteryPointItemMasterInfo? FindLotteryPointItem(long masterLotteryShopId);

    IReadOnlyList<LotteryPointItemMasterInfo> LotteryPointItems { get; }

    IReadOnlyList<HarvestScheduleMasterInfo> HarvestSchedule();
}
