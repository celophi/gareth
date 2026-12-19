using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Domain.Lotteries;

public sealed record LotteryDrawOutcome(
    LotteryRecord Lottery,
    IReadOnlyList<LotteryDrawItem> Results,
    IReadOnlyList<CharacterRecord> GrantedCharacters,
    bool IsRecorded,
    IReadOnlyList<Balance> Items,
    int? Gems,
    IReadOnlyList<GiftRecord> Gifts);
