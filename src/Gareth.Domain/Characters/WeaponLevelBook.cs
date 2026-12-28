using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Characters;

public sealed class WeaponLevelBook(IEnumerable<WeaponLevel> levels)
{
    private readonly Dictionary<int, WeaponLevel> _levels = levels.ToDictionary(level => level.WeaponType);

    public static WeaponLevelBook Empty => new([]);

    public IReadOnlyList<WeaponLevel> Stored => [.. _levels.Values.OrderBy(level => level.WeaponType)];

    internal IReadOnlyList<WeaponLevel> All(IEnumerable<int> weaponTypes) =>
        [.. weaponTypes.Union(_levels.Keys).Order().Select(LevelOf)];

    internal IReadOnlyList<WeaponLevel> Gain(IEnumerable<int> weaponTypes, int expEach, IMasterDataProvider masterDataProvider)
    {
        List<WeaponLevel> gained = [];
        foreach (var weaponType in weaponTypes.GroupBy(weaponType => weaponType).OrderBy(group => group.Key))
        {
            var table = masterDataProvider.WeaponLevelsOf(weaponType.Key);
            if (table.Count == 0 || expEach <= 0)
            {
                continue;
            }

            var before = LevelOf(weaponType.Key);
            var totalExp = Math.Min(before.Exp + (expEach * weaponType.Count()), table[^1].RequiredExp);
            var level = table.LastOrDefault(row => row.RequiredExp <= totalExp)?.Level ?? 1;
            gained.Add(Save(before with { Exp = totalExp, Level = level }));
        }

        return gained;
    }

    private WeaponLevel LevelOf(int weaponType) =>
        _levels.TryGetValue(weaponType, out var level) ? level : new WeaponLevel(weaponType, 0, 1);

    private WeaponLevel Save(WeaponLevel level)
    {
        _levels[level.WeaponType] = level;

        return level;
    }
}
