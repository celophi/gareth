using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Lotteries;

public sealed record LotteryDrawItem(long LotteryRewardId, int LotteryRewardType, bool IsNewGained);
