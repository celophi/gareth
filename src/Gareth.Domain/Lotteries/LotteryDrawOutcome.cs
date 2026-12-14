using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Lotteries;

public sealed record LotteryDrawOutcome(
    LotteryRecord Lottery,
    IReadOnlyList<LotteryDrawItem> Results,
    IReadOnlyList<CharacterRecord> GrantedCharacters);
