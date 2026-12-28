namespace Gareth.Domain.Providers.MasterData;

public sealed record LotteryMasterInfo(
    long MasterLotteryId,
    long MasterLotteryShopId,
    long MasterLotteryRateGroupId,
    int RewardCount,
    int GemCost,
    int TicketCost,
    int LimitDrawCount,
    long ConsumeItemId,
    int Point,
    int ReplaceRateGroupStep,
    long ReplaceRateGroupId)
{
    public bool IsPaidWithTicket => ConsumeItemId != 0 && TicketCost > 0;

    public bool IsPaidWithGems => !IsPaidWithTicket && GemCost > 0;

    public LotteryMasterInfo At(LotteryStepMasterInfo step) => this with
    {
        MasterLotteryRateGroupId = step.MasterLotteryRateGroupId,
        RewardCount = step.RewardCount,
        GemCost = step.GemCost,
        TicketCost = step.TicketCost,
        Point = step.Point > 0 ? step.Point : Point,
        ReplaceRateGroupStep = step.ReplaceRateGroupStep,
        ReplaceRateGroupId = step.ReplaceRateGroupId,
    };
}
