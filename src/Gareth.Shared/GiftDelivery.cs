namespace Gareth.Shared;

public sealed record GiftDelivery(int SentCount, IReadOnlyList<long> MissedUserIds);
