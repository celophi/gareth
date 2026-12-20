using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<string> EquipmentIdsOf(string characterId) => _armory.IdsWornBy(characterId);

    public EquipmentRecord EquipmentOf(string equipmentId) => _armory.PieceOf(equipmentId);

    public EquipmentChange Equip(string characterId, IReadOnlyCollection<string> equipmentIds)
    {
        _ = CharacterOf(characterId);

        foreach (var equipmentId in equipmentIds)
        {
            _ = _armory.PieceOf(equipmentId);
        }

        return ChangeWearers([characterId], equipment => equipment.WornBy(characterId, equipmentIds.Contains(equipment.EquipmentId)));
    }

    public EquipmentChange SetWearers(IReadOnlyDictionary<string, string> characterIdsByEquipmentId)
    {
        foreach (var (equipmentId, characterId) in characterIdsByEquipmentId)
        {
            _ = _armory.PieceOf(equipmentId);

            if (characterId.Length > 0)
            {
                _ = CharacterOf(characterId);
            }
        }

        return ChangeWearers([], equipment => characterIdsByEquipmentId.TryGetValue(equipment.EquipmentId, out var characterId)
            ? equipment with { CharacterId = characterId }
            : equipment);
    }

    public EquipmentRecord SetEquipmentLock(string equipmentId, bool isLocked) => _armory.SetLock(equipmentId, isLocked);

    public EquipmentUpgrade UpgradeEquipment(
        string equipmentId,
        IReadOnlyCollection<Balance> stones,
        IMasterDataProvider masterDataProvider,
        IEquipmentSubOptionService subOptionService,
        DateTimeOffset now)
    {
        var (before, exp, level, lucreCost, improvements) = _armory.PriceUpgrade(equipmentId, stones, masterDataProvider);
        _wallet.Pay([.. stones], lucreCost);
        var (after, improved) = _armory.Upgrade(before, exp, level, improvements, subOptionService);

        return new EquipmentUpgrade(
            after,
            improved,
            [.. stones.Select(stone => stone.MasterId).Distinct().Select(Items.Of)],
            _wallet.Lucre)
        {
            Missions = TrackMissions([new MissionCount(MissionTypes.RefineEquipment, 1)], masterDataProvider, now),
        };
    }

    public EquipmentReset ResetEquipment(
        string equipmentId, IMasterDataProvider masterDataProvider, IEquipmentSubOptionService subOptionService)
    {
        var (before, cost) = _armory.PriceReset(equipmentId, masterDataProvider);
        _wallet.Pay([new Balance(EquipmentResetMasterInfo.HammerItemId, cost.RequiredItemAmount)], cost.RequiredLucreValue);
        var after = _armory.Reset(before, subOptionService);

        return new EquipmentReset(after, Items.Of(EquipmentResetMasterInfo.HammerItemId), _wallet.Lucre);
    }

    public EquipmentSale SellEquipments(IReadOnlyCollection<string> equipmentIds, IMasterDataProvider masterDataProvider)
    {
        var (sold, lucre, stones, stoneIds) = _armory.Sell(equipmentIds, masterDataProvider);
        _wallet.ReceivePoints(lucre);
        _wallet.ReceiveItems(stones);

        return new EquipmentSale(sold, [.. stoneIds.Select(Items.Of)], _wallet.Lucre);
    }

    internal EquipmentRecord GrantEquipment(
        long masterEquipmentId,
        int rarity,
        long masterEquipmentMainOptionId,
        IReadOnlyList<EquipmentSubOption> subOptions,
        DateTimeOffset at) =>
        _armory.Add(masterEquipmentId, rarity, masterEquipmentMainOptionId, subOptions, at);

    private EquipmentChange ChangeWearers(IEnumerable<string> namedCharacterIds, Func<EquipmentRecord, EquipmentRecord> change)
    {
        var changes = _armory.ChangeWearers(change);
        var characterIds = changes
            .SelectMany(pair => new[] { pair.Before.CharacterId, pair.After.CharacterId })
            .Concat(namedCharacterIds)
            .ToHashSet();

        return new EquipmentChange(
            this,
            [.. AllCharacters().Where(character => characterIds.Contains(character.CharacterId))],
            [.. changes.Select(pair => pair.After)]);
    }
}
