using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers.MasterData;

public sealed record LotteryPointItemMasterInfo(
    long MasterLotteryPointItemId,
    long MasterLotteryShopId,
    int MaxLimit,
    int AutoExchangeRate = 0,
    long AutoExchangeMasterRewardGroupId = 0,
    ReleaseWindow? AutoExchangeRelease = null)
{
    public string ReleaseLabel { get; init; } = string.Empty;

    public ReleaseWindow Release { get; init; } = ReleaseWindow.Always;

    public bool IsEarnedAt(DateTimeOffset now, GameRegion region) =>
        Release.HasOpenedBy(now, region) && AutoExchangeRelease?.HasOpenedBy(now, region) != true;
}
