
namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record LotteryDataModel
{
    public long MasterLotteryId { get; init; }

    public int DrawCount { get; init; }

    public int DailyDrawCount { get; init; }

    public long LastDrawAt { get; init; }

    public long RegisteredAt { get; init; }

    public int Step { get; init; }

    public int Point { get; init; }
}
