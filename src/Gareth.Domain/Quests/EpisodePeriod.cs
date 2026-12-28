using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Quests;

internal static class EpisodePeriod
{
    public static DateTime StartOf(PlayCountReset reset, DateTimeOffset at, GameRegion region)
    {
        var gameDate = region.GameDateOf(at);

        return reset switch
        {
            PlayCountReset.Daily => gameDate,
            PlayCountReset.Weekly => gameDate.AddDays(-(((int)gameDate.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7)),
            _ => DateTime.MinValue,
        };
    }
}
