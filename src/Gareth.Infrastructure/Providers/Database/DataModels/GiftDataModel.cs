namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record GiftDataModel
{
    public string GiftId { get; init; } = string.Empty;

    public int RewardType { get; init; }

    public long ItemId { get; init; }

    public int ItemCount { get; init; }

    public long MasterReasonId { get; init; }

    public long RegisteredAt { get; init; }

    public long? ReceivedAt { get; init; }
}
