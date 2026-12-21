using Gareth.Domain.Lotteries;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record LotteryStructViewModel(
    long MasterLotteryId,
    int DrawCount,
    int DrawDailyCount,
    long LastDrawAt,
    long IssueRewardCount,
    int Step,
    int Point,
    long RegisteredAt)
{
    public static LotteryStructViewModel From(LotteryRecord lottery, DateTimeOffset now, GameRegion region) => new(
        lottery.MasterLotteryId,
        lottery.DrawCount,
        lottery.DailyDrawCountAt(now, region),
        lottery.LastDrawAt.ToUnixTimeSeconds(),
        lottery.DrawCount,
        lottery.Step,
        lottery.Point,
        lottery.RegisteredAt.ToUnixTimeSeconds());
}
