using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Equipments;

internal sealed class EquipmentLevels(IEnumerable<EquipmentLevelMasterInfo> levels, long maxLevel)
{
    private readonly List<EquipmentLevelMasterInfo> _levels = [.. levels.Where(row => row.Level <= maxLevel).OrderBy(row => row.Level)];

    public bool IsEmpty => _levels.Count == 0;

    public int MaxLevel => _levels[^1].Level;

    public int MaxExp => _levels[^1].RequiredExp;

    public EquipmentLevelMasterInfo At(int level) => _levels.Last(row => row.Level <= level);

    public int LevelOf(int exp) => _levels.Last(row => row.RequiredExp <= exp).Level;

    public int CostBetween(int exp, int newExp) =>
        _levels
            .Zip(_levels.Skip(1))
            .Sum(pair => Math.Max(0, Math.Min(newExp, pair.Second.RequiredExp) - Math.Max(exp, pair.First.RequiredExp)) * pair.First.RefineCost);

    public int ImprovementsBetween(int level, int newLevel) =>
        _levels.Count(row => row.ImprovesSubOption && row.Level > level && row.Level <= newLevel);
}
