using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Equipments;

public sealed class Armory(IEnumerable<EquipmentRecord> pieces, int sequence)
{
    public const string IdPrefix = "e";

    private readonly List<EquipmentRecord> _pieces = [.. pieces];

    public static Armory Empty => new([], 0);

    public IReadOnlyList<EquipmentRecord> Pieces => _pieces;

    public int Sequence { get; private set; } = sequence;

    internal IReadOnlyList<string> IdsWornBy(string characterId) =>
        [.. _pieces.Where(equipment => equipment.CharacterId == characterId).Select(equipment => equipment.EquipmentId)];

    internal EquipmentRecord PieceOf(string equipmentId) => _pieces[IndexOf(equipmentId)];

    internal EquipmentRecord SetLock(string equipmentId, bool isLocked) => Replace(PieceOf(equipmentId) with { IsLocked = isLocked });

    internal IReadOnlyList<(EquipmentRecord Before, EquipmentRecord After)> ChangeWearers(Func<EquipmentRecord, EquipmentRecord> change)
    {
        var changes = _pieces
            .Select(before => (Before: before, After: change(before)))
            .Where(pair => pair.After != pair.Before)
            .ToList();

        foreach (var (_, after) in changes)
        {
            _ = Replace(after);
        }

        return changes;
    }

    internal (EquipmentRecord Before, int Exp, int Level, int LucreCost, int Improvements) PriceUpgrade(
        string equipmentId, IReadOnlyCollection<Balance> stones, IMasterDataProvider masterDataProvider)
    {
        var rules = new EquipmentRules(masterDataProvider);
        var before = PieceOf(equipmentId);
        var levels = rules.LevelsOf(before.Rarity);

        if (before.Level >= levels.MaxLevel)
        {
            throw new GameException(GameErrorType.EquipmentLevelAtMaximum);
        }

        var exp = (int)Math.Min(levels.MaxExp, before.Exp + rules.ExpOf(stones));
        var level = levels.LevelOf(exp);

        return (before, exp, level, levels.CostBetween(before.Exp, exp), levels.ImprovementsBetween(before.Level, level));
    }

    internal (EquipmentRecord After, IReadOnlyList<EquipmentSubOption> Improved) Upgrade(
        EquipmentRecord before, int exp, int level, int improvements, IEquipmentSubOptionService subOptionService)
    {
        var after = before with { Exp = exp, Level = level };
        var improved = new List<EquipmentSubOption>();

        for (var i = 0; i < improvements; i++)
        {
            if (subOptionService.Improve(after) is { } subOption)
            {
                after = after.WithSubOption(subOption);
                improved.Add(subOption);
            }
        }

        return (Replace(after), improved);
    }

    internal (EquipmentRecord Before, EquipmentResetMasterInfo Cost) PriceReset(string equipmentId, IMasterDataProvider masterDataProvider)
    {
        var before = PieceOf(equipmentId);
        var cost = masterDataProvider.FindEquipmentReset(before.MasterEquipmentId, before.Rarity)
            ?? throw new GameException(
                GameErrorType.EquipmentResetUnavailable, $"Equipment {before.MasterEquipmentId} of rarity {before.Rarity} has no reset cost.");

        return (before, cost);
    }

    internal EquipmentRecord Reset(EquipmentRecord before, IEquipmentSubOptionService subOptionService) =>
        Replace(before with { Level = 1, Exp = 0, SubOptions = subOptionService.Reset(before) });

    internal (IReadOnlyList<EquipmentRecord> Sold, IReadOnlyList<Balance> Lucre, IReadOnlyList<Balance> Stones, IReadOnlyList<long> StoneIds) Sell(
        IReadOnlyCollection<string> equipmentIds, IMasterDataProvider masterDataProvider)
    {
        var rules = new EquipmentRules(masterDataProvider);
        List<EquipmentRecord> sold = [.. _pieces.Where(equipment => equipmentIds.Contains(equipment.EquipmentId))];

        if (sold.Any(equipment => equipment.IsLocked))
        {
            throw new GameException(GameErrorType.EquipmentLocked);
        }

        if (sold.Any(equipment => equipment.CharacterId.Length > 0))
        {
            throw new GameException(GameErrorType.EquipmentWorn);
        }

        var stones = rules.StonesByExp();
        if (sold.Count == 0)
        {
            return (sold, [], [], [.. stones.Select(stone => stone.MasterItemId)]);
        }

        _ = _pieces.RemoveAll(sold.Contains);

        return (
            sold,
            [.. sold.Select(equipment => new Balance(Balances.LucrePointId, rules.PriceOf(equipment)))],
            rules.StonesFor(sold, stones),
            [.. stones.Select(stone => stone.MasterItemId)]);
    }

    internal EquipmentRecord Add(
        long masterEquipmentId, int rarity, long masterEquipmentMainOptionId, IReadOnlyList<EquipmentSubOption> subOptions, DateTimeOffset at)
    {
        Sequence += 1;
        var equipment = new EquipmentRecord(
            $"{IdPrefix}{Sequence:D8}", masterEquipmentId, rarity, 1, 0, masterEquipmentMainOptionId, subOptions, string.Empty, false, at);
        _pieces.Add(equipment);

        return equipment;
    }

    internal EquipmentRecord AddGrown(
        long masterEquipmentId,
        int rarity,
        int level,
        int exp,
        long masterEquipmentMainOptionId,
        IReadOnlyList<EquipmentSubOption> subOptions,
        DateTimeOffset at) =>
        Replace(Add(masterEquipmentId, rarity, masterEquipmentMainOptionId, subOptions, at) with { Level = level, Exp = exp });

    private EquipmentRecord Replace(EquipmentRecord after)
    {
        _pieces[IndexOf(after.EquipmentId)] = after;

        return after;
    }

    private int IndexOf(string equipmentId)
    {
        var index = _pieces.FindIndex(equipment => equipment.EquipmentId == equipmentId);

        return index >= 0 ? index : throw new GameException(GameErrorType.EquipmentNotFound);
    }
}
