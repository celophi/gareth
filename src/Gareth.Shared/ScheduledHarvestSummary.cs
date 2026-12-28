namespace Gareth.Shared;

public sealed record ScheduledHarvestSummary(
    long MasterLotteryShopId,
    string Name,
    DateTimeOffset OpenAt,
    DateTimeOffset? CloseAt,
    bool IsOpen,
    bool CanOpen);
