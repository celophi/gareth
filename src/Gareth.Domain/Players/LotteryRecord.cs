namespace Gareth.Domain.Players;

public sealed record LotteryRecord(
    long MasterLotteryId,
    int DrawCount,
    DateTimeOffset LastDrawAt,
    DateTimeOffset RegisteredAt,
    int DailyDrawCount = 0)
{
    public LotteryRecord DrawnAt(DateTimeOffset at) => this with
    {
        DrawCount = DrawCount + 1,
        DailyDrawCount = DailyDrawCountAt(at) + 1,
        LastDrawAt = at,
    };

    public int DailyDrawCountAt(DateTimeOffset now) =>
        LastDrawAt.UtcDateTime.Date == now.UtcDateTime.Date ? DailyDrawCount : 0;

    public bool HasReachedLimit(int limitDrawCount) => limitDrawCount > 0 && DrawCount >= limitDrawCount;
}
