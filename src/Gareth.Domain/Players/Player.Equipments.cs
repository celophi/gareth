using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<string> EquipmentIdsOf(string characterId) =>
        [.. _equipments.Where(equipment => equipment.CharacterId == characterId).Select(equipment => equipment.EquipmentId)];

    public EquipmentRecord EquipmentOf(string equipmentId) => _equipments[IndexOfEquipment(equipmentId)];

    public EquipmentChange Equip(string characterId, IReadOnlyCollection<string> equipmentIds)
    {
        _ = CharacterOf(characterId);

        foreach (var equipmentId in equipmentIds)
        {
            _ = IndexOfEquipment(equipmentId);
        }

        return ChangeWearers([characterId], equipment => equipment.WornBy(characterId, equipmentIds.Contains(equipment.EquipmentId)));
    }

    public EquipmentChange SetWearers(IReadOnlyDictionary<string, string> characterIdsByEquipmentId)
    {
        foreach (var (equipmentId, characterId) in characterIdsByEquipmentId)
        {
            _ = IndexOfEquipment(equipmentId);

            if (characterId.Length > 0)
            {
                _ = CharacterOf(characterId);
            }
        }

        return ChangeWearers([], equipment => characterIdsByEquipmentId.TryGetValue(equipment.EquipmentId, out var characterId)
            ? equipment with { CharacterId = characterId }
            : equipment);
    }

    public EquipmentRecord SetEquipmentLock(string equipmentId, bool isLocked)
    {
        var index = IndexOfEquipment(equipmentId);
        _equipments[index] = _equipments[index] with { IsLocked = isLocked };

        return _equipments[index];
    }

    public EquipmentUpgrade UpgradeEquipment(
        string equipmentId,
        IReadOnlyCollection<Balance> stones,
        IMasterDataProvider masterDataProvider,
        IEquipmentSubOptionService subOptionService)
    {
        var rules = new EquipmentRules(masterDataProvider);
        var before = EquipmentOf(equipmentId);
        var levels = rules.LevelsOf(before.Rarity);

        if (before.Level >= levels.MaxLevel)
        {
            throw new GameException(GameErrorType.EquipmentLevelAtMaximum);
        }

        var exp = (int)Math.Min(levels.MaxExp, before.Exp + rules.ExpOf(stones));
        var level = levels.LevelOf(exp);

        if (!Items.TrySpend(stones))
        {
            throw new GameException(GameErrorType.ItemsInsufficient);
        }

        if (!Points.TrySpend([new Balance(Balances.LucrePointId, levels.CostBetween(before.Exp, exp))]))
        {
            throw new GameException(GameErrorType.LucreInsufficient);
        }

        var after = before with { Exp = exp, Level = level };
        var improved = new List<EquipmentSubOption>();
        var improvements = levels.ImprovementsBetween(before.Level, level);

        for (var i = 0; i < improvements; i++)
        {
            if (subOptionService.Improve(after) is { } subOption)
            {
                after = after.WithSubOption(subOption);
                improved.Add(subOption);
            }
        }

        _equipments[IndexOfEquipment(equipmentId)] = after;

        return new EquipmentUpgrade(
            after,
            improved,
            [.. stones.Select(stone => stone.MasterId).Distinct().Select(Items.Of)],
            Points.Of(Balances.LucrePointId));
    }

    public EquipmentReset ResetEquipment(
        string equipmentId, IMasterDataProvider masterDataProvider, IEquipmentSubOptionService subOptionService)
    {
        var before = EquipmentOf(equipmentId);
        var cost = masterDataProvider.FindEquipmentReset(before.MasterEquipmentId, before.Rarity)
            ?? throw new GameException(
                GameErrorType.EquipmentResetUnavailable, $"Equipment {before.MasterEquipmentId} of rarity {before.Rarity} has no reset cost.");

        if (!Items.TrySpend([new Balance(EquipmentResetMasterInfo.HammerItemId, cost.RequiredItemAmount)]))
        {
            throw new GameException(GameErrorType.ItemsInsufficient);
        }

        if (!Points.TrySpend([new Balance(Balances.LucrePointId, cost.RequiredLucreValue)]))
        {
            throw new GameException(GameErrorType.LucreInsufficient);
        }

        var after = before with { Level = 1, Exp = 0, SubOptions = subOptionService.Reset(before) };
        _equipments[IndexOfEquipment(equipmentId)] = after;

        return new EquipmentReset(after, Items.Of(EquipmentResetMasterInfo.HammerItemId), Points.Of(Balances.LucrePointId));
    }

    public EquipmentSale SellEquipments(IReadOnlyCollection<string> equipmentIds, IMasterDataProvider masterDataProvider)
    {
        var rules = new EquipmentRules(masterDataProvider);
        List<EquipmentRecord> sold = [.. _equipments.Where(equipment => equipmentIds.Contains(equipment.EquipmentId))];

        if (sold.Any(equipment => equipment.IsLocked))
        {
            throw new GameException(GameErrorType.EquipmentLocked);
        }

        if (sold.Any(equipment => equipment.CharacterId.Length > 0))
        {
            throw new GameException(GameErrorType.EquipmentWorn);
        }

        var stones = rules.StonesByExp();

        if (sold.Count > 0)
        {
            _ = _equipments.RemoveAll(sold.Contains);
            Points.Receive(sold.Select(equipment => new Balance(Balances.LucrePointId, rules.PriceOf(equipment))));
            Items.Receive(rules.StonesFor(sold, stones));
        }

        return new EquipmentSale(
            sold,
            [.. stones.Select(stone => Items.Of(stone.MasterItemId))],
            Points.Of(Balances.LucrePointId));
    }

    internal EquipmentRecord GrantEquipment(
        long masterEquipmentId,
        int rarity,
        long masterEquipmentMainOptionId,
        IReadOnlyList<EquipmentSubOption> subOptions,
        DateTimeOffset at)
    {
        _equipmentSeq += 1;
        var equipment = new EquipmentRecord(
            $"e{_equipmentSeq:D8}", masterEquipmentId, rarity, 1, 0, masterEquipmentMainOptionId, subOptions, string.Empty, false, at);
        _equipments.Add(equipment);

        return equipment;
    }

    private EquipmentChange ChangeWearers(IEnumerable<string> namedCharacterIds, Func<EquipmentRecord, EquipmentRecord> change)
    {
        var changes = _equipments
            .Select(before => (Before: before, After: change(before)))
            .Where(pair => pair.After != pair.Before)
            .ToList();

        foreach (var (_, after) in changes)
        {
            _equipments[IndexOfEquipment(after.EquipmentId)] = after;
        }

        var characterIds = changes
            .SelectMany(pair => new[] { pair.Before.CharacterId, pair.After.CharacterId })
            .Concat(namedCharacterIds)
            .ToHashSet();

        return new EquipmentChange(
            this,
            [.. AllCharacters().Where(character => characterIds.Contains(character.CharacterId))],
            [.. changes.Select(pair => pair.After)]);
    }

    private int IndexOfEquipment(string equipmentId)
    {
        var index = _equipments.FindIndex(equipment => equipment.EquipmentId == equipmentId);

        return index >= 0
            ? index
            : throw new GameException(GameErrorType.EquipmentNotFound);
    }
}
