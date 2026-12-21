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

    IReadOnlyList<FloorRewardMasterInfo> TowerClearRewardsOf(long masterQuestEpisodeId);

    IReadOnlyList<FloorRewardMasterInfo> AbyssClearRewardsOf(long masterQuestEpisodeId);

    IReadOnlyList<AbyssMasterInfo> Abysses();

    AbyssMasterInfo? FindAbyss(long masterAbyssId);

    AbyssMasterInfo? AbyssOfEpisode(long masterQuestEpisodeId);

    int AbyssRecoveryPriceOf(int sortOrder);

    IReadOnlyList<QuestRewardMasterInfo> TutorialRewardsOf(long masterTutorialId);

    IReadOnlyList<TreasureChestMasterInfo> TreasureChestsOf(long masterQuestChapterId);

    IReadOnlyList<QuestDropMasterInfo> QuestDropsOf(long masterQuestDropGroupId);

    QuestDropMasterInfo? FindQuestDrop(long masterQuestDropId);

    IReadOnlyList<QuestMissionMasterInfo> QuestMissionsOf(int masterQuestMissionGroupId);

    WeaponMasterInfo? FindWeapon(long masterWeaponId);

    QuestTimeRankMasterInfo? FindQuestTimeRank(long masterQuestTimeRankId);

    QuestRewardMasterInfo? FindReward(long masterRewardId);

    IReadOnlyList<LoginBonusContentMasterInfo> LoginBonusContentsOf(long masterLoginBonusId);

    IReadOnlyList<LotteryStepMasterInfo> LotteryStepsOf(long masterLotteryId);

    LotteryPointItemMasterInfo? FindLotteryPointItem(long masterLotteryShopId);

    IReadOnlyList<LotteryEquipmentMasterInfo> LotteryEquipmentsOf(long masterLotteryEquipmentGroupId);

    IReadOnlyList<EquipmentMasterInfo> EquipmentsOf(long masterLotteryEquipmentSeriesGroupId);

    IReadOnlyList<EquipmentMainOptionMasterInfo> EquipmentMainOptionsOf(int equipmentType);

    IReadOnlyList<EquipmentSubOptionMasterInfo> EquipmentSubOptionsOf(int rarity);

    IReadOnlyList<EquipmentSubOptionRateMasterInfo> EquipmentSubOptionRatesOf(int rarity);

    EquipmentMainOptionMasterInfo? FindEquipmentMainOption(long masterEquipmentMainOptionId);

    IReadOnlyList<EquipmentLevelMasterInfo> EquipmentLevels { get; }

    IReadOnlyList<EquipmentExpItemMasterInfo> EquipmentExpItems { get; }

    EquipmentSellPriceMasterInfo? FindEquipmentSellPrice(int rarity);

    EquipmentResetMasterInfo? FindEquipmentReset(long masterEquipmentId, int rarity);

    int CharacterSellPriceOf(int rarity);

    IReadOnlyList<SellItemLotteryMasterInfo> SellItemLotteryOf(long masterSellItemLotteryGroupId);

    MemoryGemMasterInfo? FindMemoryGem(long masterMemoryGemId);

    IReadOnlyList<MemoryGemLevelMasterInfo> MemoryGemLevelsOf(int masterMemoryGemLevelGroupId);

    int MemoryGemMaxLevelOf(int rarity, int limitBreakCount);

    int MemoryGemSellPriceOf(int rarity);

    int MemoryGemExpItemValueOf(long masterItemId);

    int ItemPriceOf(long masterItemId);

    int ManaBoardItemGemPriceOf(long masterItemId);

    ExchangeItemMasterInfo? FindExchangeItem(long masterExchangeItemId);

    IReadOnlyList<LoginBonusMasterInfo> LoginBonuses { get; }

    IReadOnlyList<int> CharacterLevelExpOf(int masterCharacterLevelGroupId);

    IReadOnlyList<int> UserLevelExp { get; }

    int MaxStaminaOf(int rankLevel, bool isEvent);

    IReadOnlyList<QuestCampaignMasterInfo> QuestCampaignsOf(long masterQuestChapterId, long masterQuestEpisodeId);

    StaminaItemMasterInfo? FindStaminaItem(long masterItemId);

    int StaminaGemPriceOf(int staminaType, int sortOrder);

    int CharacterExpItemValueOf(long masterItemId);

    StatusWaterItemMasterInfo? FindStatusWaterItem(long masterItemId);

    IReadOnlyList<int> StatusWaterLimitOf(long masterCharacterStatusWaterLimitId);

    IReadOnlyList<LotteryPointItemMasterInfo> LotteryPointItems { get; }

    long DefineValueOf(string defineName);

    int WeaponTypeOf(long masterWeaponId);

    IEnumerable<int> WeaponTypes();

    IReadOnlyList<MissionMasterInfo> Missions { get; }

    MissionMasterInfo? FindMission(long masterMissionId);

    IReadOnlyList<MissionAchievementMasterInfo> MissionAchievements { get; }

    IReadOnlyList<BingoSheetMasterInfo> BingoSheets { get; }

    FixedEquipmentMasterInfo? FindFixedEquipment(long masterFixedEquipmentId);
}
