using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

internal static class QuestDropRoll
{
    public const int RateScale = 10000;

    public static IReadOnlyList<QuestDropMasterInfo> Roll(IReadOnlyList<QuestDropMasterInfo> drops, IRandomProvider randomProvider) =>
        [.. drops.GroupBy(drop => drop.Group).Select(roll => Pick([.. roll], randomProvider)).OfType<QuestDropMasterInfo>()];

    private static QuestDropMasterInfo? Pick(IReadOnlyList<QuestDropMasterInfo> rows, IRandomProvider randomProvider)
    {
        var draw = randomProvider.NextInt(Math.Max(RateScale, rows.Sum(row => row.Rate)));

        foreach (var row in rows)
        {
            if (draw < row.Rate)
            {
                return row;
            }

            draw -= row.Rate;
        }

        return null;
    }
}
