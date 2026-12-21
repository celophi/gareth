using Gareth.Domain.Lotteries;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record LotteryStructViewModel(
    long MasterLotteryId,
    int DrawCount,
    int DrawDailyCount,
    GameTime LastDrawAt,
    long IssueRewardCount,
    int Step,
    int Point,
    GameTime RegisteredAt)
{
    public static LotteryStructViewModel From(LotteryRecord lottery, DateTimeOffset now, GameRegion region) => new(
        lottery.MasterLotteryId,
        lottery.DrawCount,
        lottery.DailyDrawCountAt(now, region),
        GameTime.Of(lottery.LastDrawAt),
        lottery.DrawCount,
        lottery.Step,
        lottery.Point,
        GameTime.Of(lottery.RegisteredAt));
}
