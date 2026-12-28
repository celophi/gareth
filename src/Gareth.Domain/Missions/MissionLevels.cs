using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Missions;

public static class MissionLevels
{
    public static int LevelOf(long points, IReadOnlyList<MissionAchievementMasterInfo> achievements)
    {
        var level = 1;
        var left = points;

        foreach (var row in achievements.OrderBy(row => row.FromLevel))
        {
            if (row.RequiredPoint <= 0)
            {
                level = Math.Max(level, row.ToLevel);
                continue;
            }

            var span = row.ToLevel - row.FromLevel + 1;
            var gained = (int)Math.Min(span, left / row.RequiredPoint);
            if (gained == 0)
            {
                break;
            }

            level = row.FromLevel + gained - 1;
            left -= (long)gained * row.RequiredPoint;
            if (gained < span)
            {
                break;
            }
        }

        return level;
    }

    public static IReadOnlyList<long> RewardGroupsBetween(int level, int newLevel, IReadOnlyList<MissionAchievementMasterInfo> achievements) =>
        [.. Enumerable.Range(level + 1, Math.Max(0, newLevel - level))
            .Select(reached => achievements.FirstOrDefault(row => row.FromLevel <= reached && reached <= row.ToLevel)?.MasterRewardGroupId ?? 0)
            .Where(groupId => groupId != 0)];
}
