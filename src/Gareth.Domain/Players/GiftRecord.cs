namespace Gareth.Domain.Players;

public sealed record GiftRecord(
    string GiftId,
    int RewardType,
    long ItemId,
    int ItemCount,
    long MasterReasonId,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? ReceivedAt = null)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(3650);

    public bool IsReceived => ReceivedAt is not null;

    public DateTimeOffset ExpiredAt => RegisteredAt + Lifetime;
}
