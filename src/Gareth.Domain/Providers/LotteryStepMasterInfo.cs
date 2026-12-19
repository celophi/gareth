namespace Gareth.Domain.Providers;

public sealed record LotteryStepMasterInfo(
    long MasterLotteryId,
    int Step,
    int NextStep,
    long MasterLotteryRateGroupId,
    int ReplaceRateGroupStep,
    long ReplaceRateGroupId,
    int RewardCount,
    int GemCost,
    int TicketCost,
    int Point);
