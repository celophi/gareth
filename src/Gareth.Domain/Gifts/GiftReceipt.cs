using Gareth.Domain.Characters;
using Gareth.Domain.Players;

namespace Gareth.Domain.Gifts;

public sealed record GiftReceipt(
    IReadOnlyList<GiftRecord> ReceivedGifts,
    IReadOnlyList<CharacterRecord> GrantedCharacters,
    GrantedRewards Rewards);
