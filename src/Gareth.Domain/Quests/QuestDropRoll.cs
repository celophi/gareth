using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Quests;

internal static class QuestDropRoll
{
    public const int RateScale = 10000;

    public static IReadOnlyList<QuestDropMasterInfo> Roll(
        IReadOnlyList<QuestDropMasterInfo> drops, int trialsRatio, IRandomProvider randomProvider)
    {
        if (drops.Count == 0)
        {
            return [];
        }

        var trials = TrialsOf(trialsRatio, randomProvider);

        return
        [
            .. drops.GroupBy(drop => drop.Group)
                .SelectMany(roll => Enumerable.Range(0, trials).Select(_ => Pick([.. roll], randomProvider)))
                .OfType<QuestDropMasterInfo>(),
        ];
    }

    private static int TrialsOf(int trialsRatio, IRandomProvider randomProvider)
    {
        var whole = Math.Max(trialsRatio, 0) / RateScale;
        var part = Math.Max(trialsRatio, 0) % RateScale;

        return part > 0 && randomProvider.NextInt(RateScale) < part ? whole + 1 : whole;
    }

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
