using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Equipments;

internal sealed class EquipmentRules(IMasterDataProvider masterDataProvider)
{
    private const string MaxLevelDefine = "equipment.max_level_rarity_";

    private const string SellExpRatioDefine = "EQUIPMENT_SELL_GAIN_EXP_RATIO";

    private const int RatioBase = 10_000;

    public IReadOnlyList<EquipmentExpItemMasterInfo> StonesByExp() =>
        [.. masterDataProvider.EquipmentExpItems.OrderByDescending(stone => stone.Exp)];

    public EquipmentLevels LevelsOf(int rarity)
    {
        var levels = new EquipmentLevels(masterDataProvider.EquipmentLevels, masterDataProvider.DefineValueOf($"{MaxLevelDefine}{rarity}"));

        return levels.IsEmpty ? throw new GameException(GameErrorType.MasterDataMissing) : levels;
    }

    public long ExpOf(IReadOnlyCollection<Balance> stones)
    {
        var expByItem = masterDataProvider.EquipmentExpItems.ToDictionary(stone => stone.MasterItemId, stone => stone.Exp);

        if (stones.Count == 0 || stones.Any(stone => stone.Quantity <= 0 || !expByItem.ContainsKey(stone.MasterId)))
        {
            throw new GameException(GameErrorType.UpgradeStonesInvalid);
        }

        return stones.Sum(stone => (long)stone.Quantity * expByItem[stone.MasterId]);
    }

    public int PriceOf(EquipmentRecord equipment) =>
        SellPriceOf(equipment).Price + LevelsOf(equipment.Rarity).At(equipment.Level).Price;

    public IReadOnlyList<Balance> StonesFor(IReadOnlyList<EquipmentRecord> sold, IReadOnlyList<EquipmentExpItemMasterInfo> stones)
    {
        var exp = sold.Sum(equipment => (long)SellPriceOf(equipment).BaseExp + LevelsOf(equipment.Rarity).At(equipment.Level).RequiredExp);
        var remaining = exp * masterDataProvider.DefineValueOf(SellExpRatioDefine) / RatioBase;
        var received = new List<Balance>();

        foreach (var stone in stones)
        {
            received.Add(new Balance(stone.MasterItemId, (int)(remaining / stone.Exp)));
            remaining %= stone.Exp;
        }

        return received;
    }

    private EquipmentSellPriceMasterInfo SellPriceOf(EquipmentRecord equipment) =>
        masterDataProvider.FindEquipmentSellPrice(equipment.Rarity) ?? throw new GameException(GameErrorType.MasterDataMissing);
}
