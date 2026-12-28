namespace Gareth.Domain.Providers.MasterData;

public sealed record ExchangeItemMasterInfo(
    long MasterExchangeItemId,
    int ConsumeType,
    long ConsumeItemId,
    int Amount,
    long MasterRewardGroupId,
    int LimitCount,
    int ResetType,
    long UnlockTargetMasterExchangeItemId)
{
    public const int PointConsumeType = 0;

    public const int ItemConsumeType = 1;

    public const int GemConsumeType = 2;

    public bool IsLimited => LimitCount > 0;
}
