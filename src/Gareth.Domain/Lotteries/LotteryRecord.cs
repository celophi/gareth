using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Lotteries;

public sealed record LotteryRecord(
    long MasterLotteryId,
    int DrawCount,
    DateTimeOffset LastDrawAt,
    DateTimeOffset RegisteredAt,
    int DailyDrawCount = 0,
    int Step = 0,
    int Point = 0)
{
    public LotteryRecord DrawnAt(DateTimeOffset at, GameRegion region) => this with
    {
        DrawCount = DrawCount + 1,
        DailyDrawCount = DailyDrawCountAt(at, region) + 1,
        LastDrawAt = at,
    };

    public LotteryRecord AdvancedTo(int step, int points) => this with { Step = step, Point = Point + points };

    public int DailyDrawCountAt(DateTimeOffset now, GameRegion region) =>
        region.GameDateOf(LastDrawAt) == region.GameDateOf(now) ? DailyDrawCount : 0;

    public bool HasReachedLimit(int limitDrawCount) => limitDrawCount > 0 && DrawCount >= limitDrawCount;
}
