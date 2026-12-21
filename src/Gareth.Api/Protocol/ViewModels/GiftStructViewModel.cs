using Gareth.Domain.Gifts;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record GiftStructViewModel(
    string GiftId,
    int RewardType,
    long ItemId,
    int ItemCount,
    long MasterRewardId,
    long MasterReasonId,
    bool IsReceived,
    GameTime RegisteredAt,
    GameTime StartAt,
    GameTime ExpiredAt,
    GameTime ReceivedAt)
{
    public static GiftStructViewModel From(GiftRecord gift) => new(
        gift.GiftId,
        (int)gift.RewardType,
        gift.ItemId,
        gift.ItemCount,
        0,
        gift.MasterReasonId,
        gift.IsReceived,
        GameTime.Of(gift.RegisteredAt),
        GameTime.Of(gift.RegisteredAt),
        GameTime.Of(gift.ExpiredAt),
        GameTime.Of(gift.ReceivedAt));
}
