using Gareth.Domain.Players;

namespace Gareth.Domain.Gifts;

public sealed record GiftReceipt(
    IReadOnlyList<GiftRecord> ReceivedGifts,
    GrantedRewards Rewards);
