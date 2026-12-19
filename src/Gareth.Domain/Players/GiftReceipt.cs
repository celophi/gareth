namespace Gareth.Domain.Players;

public sealed record GiftReceipt(
    IReadOnlyList<GiftRecord> ReceivedGifts,
    IReadOnlyList<CharacterRecord> GrantedCharacters,
    GrantedRewards Rewards);
