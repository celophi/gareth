using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record GiftStructViewModel(
    string GiftId,
    int RewardType,
    long ItemId,
    int ItemCount,
    long MasterRewardId,
    long MasterReasonId,
    bool IsReceived,
    long RegisteredAt,
    long StartAt,
    long ExpiredAt,
    long ReceivedAt)
{
    public static GiftStructViewModel From(GiftRecord gift) => new(
        gift.GiftId,
        gift.RewardType,
        gift.ItemId,
        gift.ItemCount,
        0,
        gift.MasterReasonId,
        gift.IsReceived,
        gift.RegisteredAt.ToUnixTimeSeconds(),
        gift.RegisteredAt.ToUnixTimeSeconds(),
        gift.ExpiredAt.ToUnixTimeSeconds(),
        gift.ReceivedAt?.ToUnixTimeSeconds() ?? 0);
}
