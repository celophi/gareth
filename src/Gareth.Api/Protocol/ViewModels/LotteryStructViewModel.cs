using Gareth.Domain.Players;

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
    public static LotteryStructViewModel From(LotteryRecord lottery, DateTimeOffset now) => new(
        lottery.MasterLotteryId,
        lottery.DrawCount,
        lottery.DailyDrawCountAt(now),
        lottery.LastDrawAt.ToUnixTimeSeconds(),
        lottery.DrawCount,
        0,
        0,
        lottery.RegisteredAt.ToUnixTimeSeconds());
}
