
namespace Gareth.Domain.Providers;

public sealed record LotteryMasterInfo(
    long MasterLotteryId,
    long MasterLotteryShopId,
    long MasterLotteryRateGroupId,
    int RewardCount,
    int GemCost,
    int TicketCost,
    int LimitDrawCount);
