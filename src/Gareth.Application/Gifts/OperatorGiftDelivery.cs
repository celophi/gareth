namespace Gareth.Application.Gifts;

public sealed record OperatorGiftDelivery(int SentCount, IReadOnlyList<long> MissedUserIds);
