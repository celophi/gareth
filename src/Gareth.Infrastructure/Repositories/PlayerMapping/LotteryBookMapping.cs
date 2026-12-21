using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class LotteryBookMapping
{
    public static PlayerDataModel WithLotteryBook(this PlayerDataModel data, Player player) => data with
    {
        Lotteries = [.. player.Lotteries.Select(lottery => new LotteryDataModel
        {
            MasterLotteryId = lottery.MasterLotteryId,
            DrawCount = lottery.DrawCount,
            DailyDrawCount = lottery.DailyDrawCount,
            LastDrawAt = lottery.LastDrawAt.ToUnixTimeSeconds(),
            RegisteredAt = lottery.RegisteredAt.ToUnixTimeSeconds(),
            Step = lottery.Step,
            Point = lottery.Point,
        })],
    };

    public static LotteryBook LotteryBookOf(PlayerDataModel data)
    {
        var book = new LotteryBook(
            data.Lotteries.Select(lottery => new LotteryRecord(
                lottery.MasterLotteryId,
                lottery.DrawCount,
                UnixTime.From(lottery.LastDrawAt),
                UnixTime.From(lottery.RegisteredAt),
                lottery.DailyDrawCount,
                lottery.Step,
                lottery.Point)));
        book.RestoreTutorial(data.CompletedTutorialIds.Contains(Player.TutorialLotteryStepId), UnixTime.From(data.RegisteredAt));

        return book;
    }
}
