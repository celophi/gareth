namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<LotteryEquipmentMasterInfo> LotteryEquipmentsOf(long masterLotteryEquipmentGroupId);

    IReadOnlyList<EquipmentMasterInfo> EquipmentsOf(long masterLotteryEquipmentSeriesGroupId);

    EquipmentMasterInfo? FindEquipment(long masterEquipmentId);

    EquipmentSeriesMasterInfo? FindEquipmentSeries(long masterEquipmentSeriesId);

    IReadOnlyList<EquipmentMainOptionMasterInfo> EquipmentMainOptionsOf(int equipmentType);

    IReadOnlyList<EquipmentSubOptionMasterInfo> EquipmentSubOptionsOf(int rarity);

    IReadOnlyList<EquipmentSubOptionRateMasterInfo> EquipmentSubOptionRatesOf(int rarity);

    EquipmentMainOptionMasterInfo? FindEquipmentMainOption(long masterEquipmentMainOptionId);

    IReadOnlyList<EquipmentLevelMasterInfo> EquipmentLevels { get; }

    IReadOnlyList<EquipmentExpItemMasterInfo> EquipmentExpItems { get; }

    EquipmentSellPriceMasterInfo? FindEquipmentSellPrice(int rarity);

    EquipmentResetMasterInfo? FindEquipmentReset(long masterEquipmentId, int rarity);

    FixedEquipmentMasterInfo? FindFixedEquipment(long masterFixedEquipmentId);
}
