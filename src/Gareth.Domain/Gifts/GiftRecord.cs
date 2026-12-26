using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Gifts;

public sealed record GiftRecord(
    string GiftId,
    RewardType RewardType,
    long ItemId,
    int ItemCount,
    long MasterReasonId,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? ReceivedAt = null)
{
    public const int LifetimeDays = 30;

    public bool IsReceived => ReceivedAt is not null;

    public DateTimeOffset? ExpiresAt =>
        MasterReasonId == GiftReasons.OverPossession ? null : RegisteredAt.AddDays(LifetimeDays);

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;
}
