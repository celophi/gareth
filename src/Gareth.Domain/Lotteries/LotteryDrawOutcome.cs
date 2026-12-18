using Gareth.Domain.Players;

namespace Gareth.Domain.Lotteries;

public sealed record LotteryDrawOutcome(
    LotteryRecord Lottery,
    IReadOnlyList<LotteryDrawItem> Results,
    IReadOnlyList<CharacterRecord> GrantedCharacters,
    bool IsRecorded);
