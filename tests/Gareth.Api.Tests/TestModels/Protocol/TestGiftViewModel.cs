namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestGiftViewModel
{
    public required string GiftId { get; init; }

    public required int RewardType { get; init; }

    public required long ItemId { get; init; }

    public required int ItemCount { get; init; }

    public required long MasterRewardId { get; init; }

    public required long MasterReasonId { get; init; }

    public required bool IsReceived { get; init; }

    public required long RegisteredAt { get; init; }

    public required long StartAt { get; init; }

    public required long ExpiredAt { get; init; }

    public required long ReceivedAt { get; init; }
}
