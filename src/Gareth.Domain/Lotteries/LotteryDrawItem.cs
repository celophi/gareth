namespace Gareth.Domain.Lotteries;

public sealed record LotteryDrawItem(long LotteryRewardId, int LotteryRewardType, bool IsNewGained);
