namespace Gareth.Domain.Providers;

public interface IMasterDataProvider
{
    QuestChapterMasterInfo GetQuestChapter(long masterQuestChapterId);

    CharacterMasterInfo GetCharacter(long masterCharacterId);

    IReadOnlyList<ManaBoardPanelMasterInfo> ManaBoardPanelsOf(long masterCharacterId);

    LotteryMasterInfo? FindLottery(long masterLotteryId);

    IReadOnlyList<LotteryRateGroup> RateGroupsOf(long masterLotteryRateGroupId);

    IReadOnlyList<LotteryRewardMasterInfo> RewardsOf(long masterLotteryRewardGroupId);

    IReadOnlyList<QuestRewardMasterInfo> QuestRewardsOf(long masterRewardGroupId);

    IReadOnlyList<QuestRewardMasterInfo> TutorialRewardsOf(long masterTutorialId);

    IReadOnlyList<TreasureChestMasterInfo> TreasureChestsOf(long masterQuestChapterId);

    IReadOnlyList<QuestDropMasterInfo> QuestDropsOf(long masterQuestDropGroupId);

    QuestDropMasterInfo? FindQuestDrop(long masterQuestDropId);

    QuestRewardMasterInfo? FindReward(long masterRewardId);

    IReadOnlyList<LotteryEquipmentMasterInfo> LotteryEquipmentsOf(long masterLotteryEquipmentGroupId);

    IReadOnlyList<EquipmentMasterInfo> EquipmentsOf(long masterLotteryEquipmentSeriesGroupId);

    IReadOnlyList<EquipmentMainOptionMasterInfo> EquipmentMainOptionsOf(int equipmentType);

    IReadOnlyList<EquipmentSubOptionMasterInfo> EquipmentSubOptionsOf(int rarity);

    IReadOnlyList<EquipmentSubOptionRateMasterInfo> EquipmentSubOptionRatesOf(int rarity);

    EquipmentMainOptionMasterInfo? FindEquipmentMainOption(long masterEquipmentMainOptionId);

    IReadOnlyList<EquipmentLevelMasterInfo> EquipmentLevels { get; }

    IReadOnlyList<EquipmentExpItemMasterInfo> EquipmentExpItems { get; }

    EquipmentSellPriceMasterInfo? FindEquipmentSellPrice(int rarity);

    int ItemPriceOf(long masterItemId);

    long DefineValueOf(string defineName);

    int WeaponTypeOf(long masterWeaponId);
}
