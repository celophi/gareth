using System.Globalization;
using System.Text.Json;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed class MasterDataProvider(MasterDataOptions options) : IMasterDataProvider
{
    private const int OtherMissionCompleteUnlockingType = 1;

    private static readonly JsonSerializerOptions SerializationOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly Dictionary<long, QuestChapterMasterInfo> questChapters = Load("MasterQuestChapter.json", ReadQuestChapters, options.Directory);
    private readonly Dictionary<long, CharacterMasterInfo> characters = Load("MasterCharacter.json", ReadCharacters, options.Directory);
    private readonly Dictionary<long, CharacterManaBoardRow> manaBoardsByCharacter = Load("MasterCharacter.json", ReadManaBoardsByCharacter, options.Directory);
    private readonly Dictionary<long, int> manaBoardPanelGroups = Load("MasterManaBoard.json", ReadManaBoardPanelGroups, options.Directory);
    private readonly Dictionary<int, List<ManaBoardPanelRow>> manaBoardPanels = Load("MasterManaBoardPanel.json", ReadManaBoardPanels, options.Directory);
    private readonly Dictionary<long, LotteryMasterInfo> lotteries = Load("MasterLottery.json", ReadLotteries, options.Directory);
    private readonly Dictionary<long, List<LotteryRateGroup>> rateGroups = Load("MasterLotteryRate.json", ReadRateGroups, options.Directory);
    private readonly Dictionary<long, List<LotteryRewardMasterInfo>> rewards = Load("MasterLotteryReward.json", ReadRewards, options.Directory);
    private readonly Dictionary<long, List<QuestRewardMasterInfo>> questRewards = Load("MasterReward.json", ReadQuestRewards, options.Directory);
    private readonly Dictionary<long, List<LotteryEquipmentMasterInfo>> lotteryEquipments = Load("MasterLotteryEquipment.json", ReadLotteryEquipments, options.Directory);
    private readonly Dictionary<long, List<EquipmentMasterInfo>> equipments = LoadEquipments(options.Directory);
    private readonly Dictionary<int, List<EquipmentMainOptionMasterInfo>> equipmentMainOptions = Load("MasterEquipmentMainOption.json", ReadEquipmentMainOptions, options.Directory);
    private readonly Dictionary<int, List<EquipmentSubOptionMasterInfo>> equipmentSubOptions = Load("MasterEquipmentSubOption.json", ReadEquipmentSubOptions, options.Directory);
    private readonly Dictionary<int, List<EquipmentSubOptionRateMasterInfo>> equipmentSubOptionRates = Load("MasterEquipmentSubOptionRate.json", ReadEquipmentSubOptionRates, options.Directory);
    private readonly Dictionary<int, EquipmentLevelMasterInfo> equipmentLevels = Load("MasterEquipmentLevel.json", ReadEquipmentLevels, options.Directory);
    private readonly Dictionary<long, EquipmentExpItemMasterInfo> equipmentExpItems = Load("MasterEquipmentExpItem.json", ReadEquipmentExpItems, options.Directory);
    private readonly Dictionary<int, EquipmentSellPriceMasterInfo> equipmentSellPrices = Load("MasterEquipmentSellPrice.json", ReadEquipmentSellPrices, options.Directory);
    private readonly Dictionary<long, int> equipmentResetGroups = Load("MasterEquipment.json", ReadEquipmentResetGroups, options.Directory);
    private readonly Dictionary<(int GroupId, int Rarity), EquipmentResetMasterInfo> equipmentResets = Load("MasterEquipmentReset.json", ReadEquipmentResets, options.Directory);
    private readonly Dictionary<long, int> itemPrices = ItemTables
        .SelectMany(table => Load($"{table}.json", stream => ReadItemPrices(stream, $"{table}Id"), options.Directory))
        .ToDictionary();
    private readonly Dictionary<long, ExchangeItemMasterInfo> exchangeItems = Load("MasterExchangeItem.json", ReadExchangeItems, options.Directory);
    private readonly Dictionary<long, int> manaBoardItemGemPrices = Load(
        "MasterManaBoardItem.json", stream => ReadItemColumn(stream, "MasterManaBoardItemId", "Value"), options.Directory);
    private readonly Dictionary<string, long> defineValues = Load("MasterDefineValue.json", ReadDefineValues, options.Directory);
    private readonly Dictionary<long, long> tutorialRewardGroups = Load("MasterTutorial.json", ReadTutorialRewardGroups, options.Directory);
    private readonly Dictionary<long, List<TreasureChestMasterInfo>> treasureChests = Load("MasterTreasureChest.json", ReadTreasureChests, options.Directory);
    private readonly Dictionary<long, QuestDropMasterInfo> questDrops = Load("MasterQuestDrop.json", ReadQuestDrops, options.Directory);
    private readonly Dictionary<int, List<QuestMissionMasterInfo>> questMissions = Load("MasterQuestMission.json", ReadQuestMissions, options.Directory);
    private readonly Dictionary<long, QuestTimeRankMasterInfo> questTimeRanks = Load("MasterQuestTimeRank.json", ReadQuestTimeRanks, options.Directory);
    private readonly Dictionary<long, List<LoginBonusContentMasterInfo>> loginBonusContents = Load("MasterLoginBonusContent.json", ReadLoginBonusContents, options.Directory);
    private readonly Dictionary<long, List<LotteryStepMasterInfo>> lotterySteps = Load("MasterLotteryStep.json", ReadLotterySteps, options.Directory);
    private readonly Dictionary<long, LotteryPointItemRow> lotteryPointItems = Load("MasterLotteryPointItem.json", ReadLotteryPointItems, options.Directory);
    private readonly Dictionary<long, LoginBonusRow> loginBonuses = Load("MasterLoginBonus.json", ReadLoginBonuses, options.Directory);
    private readonly Dictionary<string, ReleaseWindow> releases = Load("MasterRelease.json", ReadReleases, options.Directory);
    private readonly Dictionary<long, AbyssRow> abysses = Load("MasterAbyss.json", ReadAbysses, options.Directory);
    private readonly Dictionary<int, int> abyssRecoveryPrices = Load(
        "MasterAbyssProduct.json", stream => ReadItemColumnByInt(stream, "SortOrder", "Price"), options.Directory);
    private readonly Dictionary<long, List<FloorRewardRow>> towerClearRewards = Load(
        "MasterRewardTowerClear.json", stream => ReadFloorRewards(stream, "MasterRewardTowerClearId", "MasterRewardTowerClearGroupId"), options.Directory);
    private readonly Dictionary<long, List<FloorRewardRow>> abyssClearRewards = Load(
        "MasterRewardAbyssClear.json", stream => ReadFloorRewards(stream, "MasterRewardAbyssClearId", "MasterRewardAbyssClearGroupId"), options.Directory);
    private readonly Dictionary<int, List<int>> characterLevels = Load("MasterCharacterLevel.json", ReadCharacterLevels, options.Directory);
    private readonly Dictionary<int, int> userLevels = Load("MasterUserLevel.json", ReadUserLevels, options.Directory);
    private readonly Dictionary<long, int> characterExpItems = Load(
        "MasterCharacterExpItem.json", stream => ReadItemColumn(stream, "MasterCharacterExpItemId", "Value"), options.Directory);
    private readonly Dictionary<long, StatusWaterItemMasterInfo> statusWaterItems = Load("MasterStatusWaterItem.json", ReadStatusWaterItems, options.Directory);
    private readonly Dictionary<long, List<int>> statusWaterLimits = Load("MasterCharacterStatusWaterLimit.json", ReadStatusWaterLimits, options.Directory);
    private readonly Dictionary<long, WeaponMasterInfo> weapons = Load("MasterWeapon.json", ReadWeapons, options.Directory);
    private readonly Dictionary<long, int> episodeStaminaTypes = Load("MasterQuestEpisode.json", ReadEpisodeStaminaTypes, options.Directory);
    private readonly Dictionary<long, int> episodeTypes = Load("MasterQuestEpisode.json", ReadEpisodeTypes, options.Directory);
    private readonly Dictionary<long, long> episodeMemoryGemChapters = LoadEpisodeMemoryGemChapters(options.Directory);
    private readonly Dictionary<int, int> characterSellPrices = Load(
        "MasterCharacterSellPrice.json", stream => ReadItemColumn(stream, "Rarity", "Price").ToDictionary(pair => (int)pair.Key, pair => pair.Value), options.Directory);
    private readonly Dictionary<long, List<SellItemLotteryMasterInfo>> sellItemLotteries = Load("MasterSellItemLottery.json", ReadSellItemLotteries, options.Directory);
    private readonly Dictionary<long, MemoryGemMasterInfo> memoryGems = Load("MasterMemoryGem.json", ReadMemoryGems, options.Directory);
    private readonly Dictionary<int, List<MemoryGemLevelMasterInfo>> memoryGemLevels = Load("MasterMemoryGemLevel.json", ReadMemoryGemLevels, options.Directory);
    private readonly Dictionary<(int Rarity, int LimitBreakCount), int> memoryGemMaxLevels = Load("MasterMemoryGemLimitBreak.json", ReadMemoryGemMaxLevels, options.Directory);
    private readonly Dictionary<int, int> memoryGemSellPrices = Load(
        "MasterMemoryGemSellPrice.json", stream => ReadItemColumn(stream, "Rarity", "Price").ToDictionary(pair => (int)pair.Key, pair => pair.Value), options.Directory);
    private readonly Dictionary<long, int> memoryGemExpItems = Load(
        "MasterMemoryGemExpItem.json", stream => ReadItemColumn(stream, "MasterMemoryGemExpItemId", "Value"), options.Directory);
    private readonly Dictionary<long, QuestCampaignRow> questCampaigns = Load("MasterQuestCampaign.json", ReadQuestCampaigns, options.Directory);
    private readonly Dictionary<int, UserLevelRow> userLevelRows = Load("MasterUserLevel.json", ReadUserLevelRows, options.Directory);
    private readonly Dictionary<long, StaminaItemMasterInfo> staminaItems = Load("MasterStaminaItem.json", ReadStaminaItems, options.Directory);
    private readonly Dictionary<(int StaminaType, int SortOrder), int> staminaGemPrices = Load("MasterStaminaProduct.json", ReadStaminaGemPrices, options.Directory);
    private readonly Dictionary<long, MissionRow> missionRows = Load("MasterMission.json", ReadMissionRows, options.Directory);
    private readonly Dictionary<long, MissionAchievementRow> missionAchievementRows = Load(
        "MasterMissionAchievement.json", ReadMissionAchievementRows, options.Directory);
    private readonly Dictionary<long, BingoSheetRow> bingoSheetRows = Load("MasterBingoMissionSheet.json", ReadBingoSheetRows, options.Directory);
    private readonly Dictionary<long, List<BingoCellMasterInfo>> bingoCells = Load("MasterBingoMissionCell.json", ReadBingoCells, options.Directory);
    private readonly Dictionary<long, FixedEquipmentRow> fixedEquipmentRows = Load("MasterFixedEquipment.json", ReadFixedEquipmentRows, options.Directory);
    private readonly Dictionary<long, List<FixedEquipmentSubOptionMasterInfo>> fixedEquipmentSubOptions = Load(
        "MasterFixedEquipmentSubOption.json", ReadFixedEquipmentSubOptions, options.Directory);
    private Dictionary<long, MissionMasterInfo>? missions;
    private List<BingoSheetMasterInfo>? bingoSheets;

    public QuestChapterMasterInfo GetQuestChapter(long masterQuestChapterId) =>
        questChapters.TryGetValue(masterQuestChapterId, out var chapter)
            ? chapter with
            {
                StaminaType = episodeStaminaTypes.GetValueOrDefault(chapter.MasterQuestEpisodeId, QuestChapterMasterInfo.NormalStaminaType),
                MasterMemoryGemId = episodeMemoryGemChapters.GetValueOrDefault(masterQuestChapterId),
                EpisodeType = episodeTypes.GetValueOrDefault(chapter.MasterQuestEpisodeId),
            }
            : new QuestChapterMasterInfo(masterQuestChapterId, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    public int MaxStaminaOf(int rankLevel, bool isEvent) =>
        userLevelRows.TryGetValue(rankLevel, out var row) ? isEvent ? row.MaxStaminaEvent : row.MaxStamina : 0;

    public IReadOnlyList<QuestCampaignMasterInfo> QuestCampaignsOf(long masterQuestChapterId, long masterQuestEpisodeId) =>
        [
            .. questCampaigns.Values
                .Where(row => (row.MasterQuestChapterId != 0 && row.MasterQuestChapterId == masterQuestChapterId)
                    || (row.MasterQuestChapterId == 0 && row.MasterQuestEpisodeId == masterQuestEpisodeId))
                .Select(row => new QuestCampaignMasterInfo(
                    row.MasterQuestEpisodeId, row.MasterQuestChapterId, row.ConsumeStaminaRatio, ReleaseOf(row.ReleaseLabel))),
        ];

    public StaminaItemMasterInfo? FindStaminaItem(long masterItemId) => staminaItems.GetValueOrDefault(masterItemId);

    public int StaminaGemPriceOf(int staminaType, int sortOrder) => staminaGemPrices.GetValueOrDefault((staminaType, sortOrder));

    public CharacterMasterInfo GetCharacter(long masterCharacterId) =>
        characters.TryGetValue(masterCharacterId, out var character)
            ? character
            : new CharacterMasterInfo(masterCharacterId, CompanionRarity, 0);

    public IReadOnlyList<ManaBoardPanelMasterInfo> ManaBoardPanelsOf(long masterCharacterId) =>
        manaBoardsByCharacter.TryGetValue(masterCharacterId, out var character)
        && manaBoardPanelGroups.TryGetValue(character.MasterManaBoardId, out var panelGroup)
        && manaBoardPanels.TryGetValue(panelGroup, out var panels)
            ? [.. panels.Select(panel => new ManaBoardPanelMasterInfo(
                panel.MasterManaBoardPanelId,
                panel.RequiredRarity,
                panel.RequiredLevel,
                panel.StatusType,
                panel.SortOrder,
                panel.MaterialsFor(character.Attribute)))]
            : [];

    public LotteryMasterInfo? FindLottery(long masterLotteryId) =>
        lotteries.TryGetValue(masterLotteryId, out var lottery) ? lottery : null;

    public IReadOnlyList<LotteryRateGroup> RateGroupsOf(long masterLotteryRateGroupId) =>
        rateGroups.TryGetValue(masterLotteryRateGroupId, out var groups) ? groups : [];

    public IReadOnlyList<LotteryRewardMasterInfo> RewardsOf(long masterLotteryRewardGroupId) =>
        rewards.TryGetValue(masterLotteryRewardGroupId, out var rows) ? rows : [];

    public IReadOnlyList<QuestRewardMasterInfo> QuestRewardsOf(long masterRewardGroupId) =>
        questRewards.TryGetValue(masterRewardGroupId, out var rows) ? rows : [];

    public IReadOnlyList<FloorRewardMasterInfo> TowerClearRewardsOf(long masterQuestEpisodeId) =>
        FloorRewardsOf(towerClearRewards, masterQuestEpisodeId);

    public IReadOnlyList<FloorRewardMasterInfo> AbyssClearRewardsOf(long masterQuestEpisodeId) =>
        FloorRewardsOf(abyssClearRewards, masterQuestEpisodeId);

    public IReadOnlyList<AbyssMasterInfo> Abysses() => [.. abysses.Values.Select(AbyssOf)];

    public AbyssMasterInfo? FindAbyss(long masterAbyssId) => abysses.TryGetValue(masterAbyssId, out var row) ? AbyssOf(row) : null;

    public AbyssMasterInfo? AbyssOfEpisode(long masterQuestEpisodeId) =>
        abysses.Values.FirstOrDefault(row => row.MasterQuestEpisodeId == masterQuestEpisodeId) is { } row ? AbyssOf(row) : null;

    public int AbyssRecoveryPriceOf(int sortOrder) =>
        abyssRecoveryPrices.TryGetValue(sortOrder, out var price)
            ? price
            : abyssRecoveryPrices.Count > 0 ? abyssRecoveryPrices.MaxBy(pair => pair.Key).Value : 0;

    public IReadOnlyList<QuestRewardMasterInfo> TutorialRewardsOf(long masterTutorialId) =>
        tutorialRewardGroups.TryGetValue(masterTutorialId, out var rewardGroup) ? QuestRewardsOf(rewardGroup) : [];

    public IReadOnlyList<TreasureChestMasterInfo> TreasureChestsOf(long masterQuestChapterId) =>
        treasureChests.TryGetValue(masterQuestChapterId, out var rows) ? rows : [];

    public IReadOnlyList<QuestMissionMasterInfo> QuestMissionsOf(int masterQuestMissionGroupId) =>
        questMissions.TryGetValue(masterQuestMissionGroupId, out var rows) ? rows : [];

    public QuestTimeRankMasterInfo? FindQuestTimeRank(long masterQuestTimeRankId) =>
        questTimeRanks.GetValueOrDefault(masterQuestTimeRankId);

    public IReadOnlyList<QuestDropMasterInfo> QuestDropsOf(long masterQuestDropGroupId) =>
        QuestDropGroups.TryGetValue(masterQuestDropGroupId, out var rows) ? rows : [];

    public QuestDropMasterInfo? FindQuestDrop(long masterQuestDropId) =>
        questDrops.TryGetValue(masterQuestDropId, out var drop) ? drop : null;

    public QuestRewardMasterInfo? FindReward(long masterRewardId) =>
        RewardsById.TryGetValue(masterRewardId, out var reward) ? reward : null;

    public IReadOnlyList<LoginBonusContentMasterInfo> LoginBonusContentsOf(long masterLoginBonusId) =>
        loginBonusContents.TryGetValue(masterLoginBonusId, out var rows) ? rows : [];

    public IReadOnlyList<LotteryStepMasterInfo> LotteryStepsOf(long masterLotteryId) =>
        lotterySteps.TryGetValue(masterLotteryId, out var rows) ? rows : [];

    public LotteryPointItemMasterInfo? FindLotteryPointItem(long masterLotteryShopId) =>
        lotteryPointItems.TryGetValue(masterLotteryShopId, out var row) ? PointItemOf(row) : null;

    public IReadOnlyList<LotteryPointItemMasterInfo> LotteryPointItems =>
        [.. lotteryPointItems.Values.OrderBy(row => row.MasterLotteryPointItemId).Select(PointItemOf)];

    public IReadOnlyList<int> CharacterLevelExpOf(int masterCharacterLevelGroupId) =>
        characterLevels.TryGetValue(masterCharacterLevelGroupId, out var rows) ? rows : [];

    public IReadOnlyList<int> UserLevelExp => [.. userLevels.OrderBy(level => level.Key).Select(level => level.Value)];

    public int CharacterExpItemValueOf(long masterItemId) => characterExpItems.GetValueOrDefault(masterItemId);

    public StatusWaterItemMasterInfo? FindStatusWaterItem(long masterItemId) => statusWaterItems.GetValueOrDefault(masterItemId);

    public IReadOnlyList<int> StatusWaterLimitOf(long masterCharacterStatusWaterLimitId) =>
        statusWaterLimits.TryGetValue(masterCharacterStatusWaterLimitId, out var limits) ? limits : [];

    public IReadOnlyList<LoginBonusMasterInfo> LoginBonuses =>
        [.. loginBonuses.Values.OrderBy(row => row.MasterLoginBonusId).Select(row => new LoginBonusMasterInfo(
            row.MasterLoginBonusId, row.LoginBonusTargetType, row.TargetValue, row.Laps, ReleaseOf(row.ReleaseLabel)))];

    public IReadOnlyList<LotteryEquipmentMasterInfo> LotteryEquipmentsOf(long masterLotteryEquipmentGroupId) =>
        lotteryEquipments.TryGetValue(masterLotteryEquipmentGroupId, out var rows) ? rows : [];

    public IReadOnlyList<EquipmentMasterInfo> EquipmentsOf(long masterLotteryEquipmentSeriesGroupId) =>
        equipments.TryGetValue(masterLotteryEquipmentSeriesGroupId, out var rows) ? rows : [];

    public IReadOnlyList<EquipmentMainOptionMasterInfo> EquipmentMainOptionsOf(int equipmentType) =>
        equipmentMainOptions.TryGetValue(equipmentType, out var rows) ? rows : [];

    public IReadOnlyList<EquipmentSubOptionMasterInfo> EquipmentSubOptionsOf(int rarity) =>
        equipmentSubOptions.TryGetValue(rarity, out var rows) ? rows : [];

    public IReadOnlyList<EquipmentSubOptionRateMasterInfo> EquipmentSubOptionRatesOf(int rarity) =>
        equipmentSubOptionRates.TryGetValue(rarity, out var rows) ? rows : [];

    public EquipmentMainOptionMasterInfo? FindEquipmentMainOption(long masterEquipmentMainOptionId) =>
        equipmentMainOptions.Values.SelectMany(rows => rows)
            .FirstOrDefault(row => row.MasterEquipmentMainOptionId == masterEquipmentMainOptionId);

    public IReadOnlyList<EquipmentLevelMasterInfo> EquipmentLevels => [.. equipmentLevels.Values];

    public IReadOnlyList<EquipmentExpItemMasterInfo> EquipmentExpItems => [.. equipmentExpItems.Values];

    public EquipmentSellPriceMasterInfo? FindEquipmentSellPrice(int rarity) => equipmentSellPrices.GetValueOrDefault(rarity);

    public EquipmentResetMasterInfo? FindEquipmentReset(long masterEquipmentId, int rarity) =>
        equipmentResetGroups.TryGetValue(masterEquipmentId, out var groupId) ? equipmentResets.GetValueOrDefault((groupId, rarity)) : null;

    public int CharacterSellPriceOf(int rarity) => characterSellPrices.GetValueOrDefault(rarity);

    public IReadOnlyList<SellItemLotteryMasterInfo> SellItemLotteryOf(long masterSellItemLotteryGroupId) =>
        sellItemLotteries.TryGetValue(masterSellItemLotteryGroupId, out var rows) ? rows : [];

    public MemoryGemMasterInfo? FindMemoryGem(long masterMemoryGemId) => memoryGems.GetValueOrDefault(masterMemoryGemId);

    public IReadOnlyList<MemoryGemLevelMasterInfo> MemoryGemLevelsOf(int masterMemoryGemLevelGroupId) =>
        memoryGemLevels.TryGetValue(masterMemoryGemLevelGroupId, out var rows) ? rows : [];

    public int MemoryGemMaxLevelOf(int rarity, int limitBreakCount) => memoryGemMaxLevels.GetValueOrDefault((rarity, limitBreakCount));

    public int MemoryGemSellPriceOf(int rarity) => memoryGemSellPrices.GetValueOrDefault(rarity);

    public int MemoryGemExpItemValueOf(long masterItemId) => memoryGemExpItems.GetValueOrDefault(masterItemId);

    public int ItemPriceOf(long masterItemId) => itemPrices.GetValueOrDefault(masterItemId);

    public int ManaBoardItemGemPriceOf(long masterItemId) => manaBoardItemGemPrices.GetValueOrDefault(masterItemId);

    public ExchangeItemMasterInfo? FindExchangeItem(long masterExchangeItemId) => exchangeItems.GetValueOrDefault(masterExchangeItemId);

    public long DefineValueOf(string defineName) => defineValues.GetValueOrDefault(defineName);

    private Dictionary<long, QuestRewardMasterInfo> RewardsById =>
        rewardsById ??= questRewards.Values.SelectMany(rows => rows).ToDictionary(row => row.MasterRewardId);

    private Dictionary<long, QuestRewardMasterInfo>? rewardsById;

    public IReadOnlyList<MissionMasterInfo> Missions => [.. MissionsById.Values];

    public MissionMasterInfo? FindMission(long masterMissionId) => MissionsById.GetValueOrDefault(masterMissionId);

    public IReadOnlyList<MissionAchievementMasterInfo> MissionAchievements =>
        [.. missionAchievementRows.Values
            .OrderBy(row => row.FromLevel)
            .Select(row => new MissionAchievementMasterInfo(row.FromLevel, row.ToLevel, row.RequiredPoint, row.MasterRewardGroupId))];

    public IReadOnlyList<BingoSheetMasterInfo> BingoSheets => bingoSheets ??=
        [.. bingoSheetRows.Values
            .OrderBy(row => row.GroupId)
            .ThenBy(row => row.Index)
            .Select(row => new BingoSheetMasterInfo(
                row.MasterBingoMissionSheetId,
                row.GroupId,
                row.Index,
                [
                    row.BingoLineRewardGroupId1, row.BingoLineRewardGroupId2, row.BingoLineRewardGroupId3, row.BingoLineRewardGroupId4,
                    row.BingoLineRewardGroupId5, row.BingoLineRewardGroupId6, row.BingoLineRewardGroupId7, row.BingoLineRewardGroupId8,
                ],
                row.CompleteRewardGroupId,
                bingoCells.TryGetValue(row.MasterBingoMissionSheetId, out var cells) ? cells : [],
                ReleaseOf(row.ReleaseLabel)))];

    public FixedEquipmentMasterInfo? FindFixedEquipment(long masterFixedEquipmentId) =>
        fixedEquipmentRows.TryGetValue(masterFixedEquipmentId, out var row)
            ? new FixedEquipmentMasterInfo(
                row.MasterFixedEquipmentId,
                row.MasterEquipmentId,
                row.Rarity,
                row.Level,
                row.MasterEquipmentMainOptionId,
                fixedEquipmentSubOptions.TryGetValue(masterFixedEquipmentId, out var subOptions) ? subOptions : [])
            : null;

    private Dictionary<long, MissionMasterInfo> MissionsById => missions ??= missionRows.Values.ToDictionary(
        row => row.MasterMissionId,
        row => new MissionMasterInfo(
            row.MasterMissionId,
            row.MissionCategory,
            row.MissionType,
            row.MissionUnlockingType == OtherMissionCompleteUnlockingType ? row.UnlockingTriggerId : 0,
            row.ConditionValueN,
            row.ConditionValueA ?? string.Empty,
            row.ConditionValueB ?? string.Empty,
            row.MasterRewardGroupId,
            row.Point,
            ReleaseOf(row.ReleaseLabel)));

    private Dictionary<long, List<QuestDropMasterInfo>> QuestDropGroups =>
        questDropGroups ??= questDrops.Values
            .GroupBy(drop => drop.MasterQuestDropGroupId)
            .ToDictionary(group => group.Key, group => group.ToList());

    private Dictionary<long, List<QuestDropMasterInfo>>? questDropGroups;

    public int WeaponTypeOf(long masterWeaponId) =>
        weapons.TryGetValue(masterWeaponId, out var weapon) ? weapon.WeaponType : LanceWeaponType;

    public WeaponMasterInfo? FindWeapon(long masterWeaponId) => weapons.GetValueOrDefault(masterWeaponId);

    public IEnumerable<int> WeaponTypes() => weapons.Values.Select(weapon => weapon.WeaponType).Distinct().Order();

    private const int LanceWeaponType = 8;

    private static readonly string[] ItemTables =
    [
        "MasterBattleItem",
        "MasterBoostItem",
        "MasterCharacterAwakeItem",
        "MasterCharacterExpItem",
        "MasterEquipmentExpItem",
        "MasterManaBoardItem",
        "MasterMemoryGemExpItem",
        "MasterStaminaItem",
    ];

    private const int CompanionRarity = 3;

    private const int NormalDifficulty = 1;

    private const long ElementMaterialBaseId = 1040000;

    private const int ElementMaterialStep = 1000;

    private const long CommonManaBoardMaterialId = 1049000;

    private static Dictionary<TKey, TValue> Load<TKey, TValue>(
        string fileName,
        Func<Stream, Dictionary<TKey, TValue>> read,
        string directory)
        where TKey : notnull
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            return [];
        }

        using var stream = File.OpenRead(path);

        return read(stream);
    }

    private static Dictionary<long, QuestChapterMasterInfo> ReadQuestChapters(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestChapterRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestChapterId, row => new QuestChapterMasterInfo(
                row.MasterQuestChapterId,
                row.MasterQuestEpisodeId,
                row.ConsumeStamina,
                row.RewardUserExp,
                row.RewardUnitExp,
                row.RewardGold,
                row.FirstClearMasterRewardGroupId,
                row.ClearMasterRewardGroupId,
                row.MasterQuestMissionGroupId,
                row.MasterQuestTimeRankId)
            {
                CanContinue = row.CanContinue != 0,
                MaxContinueCount = row.MaxContinueCount,
                ContinueGemAmount = row.ContinueGemAmount,
                ChapterNum = row.ChapterNum,
                ChapterUnlockValue = row.ChapterUnlockValue,
            });

    private static Dictionary<long, CharacterMasterInfo> ReadCharacters(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterCharacterId, row => new CharacterMasterInfo(
                row.MasterCharacterId, row.Rarity, row.MasterWeaponId, row.MasterCharacterLevelGroupId, row.MasterCharacterStatusWaterLimitId,
                row.MasterIdentityId)
            {
                CharacterType = row.CharacterType,
                Attribute = row.Attribute,
                LimitbreakTargetCharacterId = row.LimitbreakTargetCharacterId,
                LimitbreakMaterialCharacterId = row.LimitbreakMaterialCharacterId,
                MasterSellItemLotteryGroupId1 = row.MasterSellItemLotteryGroupId1,
                MasterSellItemLotteryGroupId2 = row.MasterSellItemLotteryGroupId2,
            });

    private static Dictionary<int, List<int>> ReadCharacterLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterLevelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterCharacterLevelGroupId)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Level).Select(row => row.RequiredExp).ToList());

    private static Dictionary<long, int> ReadEpisodeTypes(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestEpisodeRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestEpisodeId, row => row.EpisodeType);

    private static Dictionary<long, int> ReadEpisodeStaminaTypes(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestEpisodeRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestEpisodeId, row => row.StaminaType);

    private static Dictionary<long, long> LoadEpisodeMemoryGemChapters(string directory)
    {
        var gemsByEpisode = Load("MasterQuestEpisode.json", ReadEpisodeMemoryGems, directory);
        var chapters = Load("MasterQuestChapter.json", ReadMemoryGemAreas, directory);

        return chapters.Values
            .Where(chapter => chapter.Difficulty == NormalDifficulty && chapter.MemoryGemUnlockArea > 0
                && gemsByEpisode.ContainsKey(chapter.MasterQuestEpisodeId))
            .GroupBy(chapter => chapter.MasterQuestEpisodeId)
            .ToDictionary(
                group => group.MaxBy(chapter => chapter.MemoryGemUnlockArea)!.MasterQuestChapterId,
                group => gemsByEpisode[group.Key]);
    }

    private static Dictionary<long, long> ReadEpisodeMemoryGems(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestEpisodeRow>>(stream, SerializationOptions)!
            .Where(row => row.MasterMemoryGemId != 0)
            .ToDictionary(row => row.MasterQuestEpisodeId, row => row.MasterMemoryGemId);

    private static Dictionary<long, QuestChapterRow> ReadMemoryGemAreas(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestChapterRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterQuestChapterId);

    private static Dictionary<long, MissionRow> ReadMissionRows(Stream stream) =>
        JsonSerializer.Deserialize<List<MissionRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterMissionId);

    private static Dictionary<long, MissionAchievementRow> ReadMissionAchievementRows(Stream stream) =>
        JsonSerializer.Deserialize<List<MissionAchievementRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterMissionAchievementId);

    private static Dictionary<long, BingoSheetRow> ReadBingoSheetRows(Stream stream) =>
        JsonSerializer.Deserialize<List<BingoSheetRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterBingoMissionSheetId);

    private static Dictionary<long, List<BingoCellMasterInfo>> ReadBingoCells(Stream stream) =>
        JsonSerializer.Deserialize<List<BingoCellRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterBingoMissionSheetId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(row => row.Position).Select(row => new BingoCellMasterInfo(row.Position, row.MasterMissionId)).ToList());

    private static Dictionary<long, FixedEquipmentRow> ReadFixedEquipmentRows(Stream stream) =>
        JsonSerializer.Deserialize<List<FixedEquipmentRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterFixedEquipmentId);

    private static Dictionary<long, List<FixedEquipmentSubOptionMasterInfo>> ReadFixedEquipmentSubOptions(Stream stream) =>
        JsonSerializer.Deserialize<List<FixedEquipmentSubOptionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterFixedEquipmentId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(row => row.MasterFixedEquipmentSubOptionId)
                    .Select(row => new FixedEquipmentSubOptionMasterInfo(row.MasterEquipmentSubOptionId, row.Value, row.ValueUpCount))
                    .ToList());

    private static Dictionary<long, List<SellItemLotteryMasterInfo>> ReadSellItemLotteries(Stream stream) =>
        JsonSerializer.Deserialize<List<SellItemLotteryRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterSellItemLotteryGroupId)
            .ToDictionary(group => group.Key, group => group.Select(row => new SellItemLotteryMasterInfo(row.MasterRewardId, row.Rate)).ToList());

    private static Dictionary<long, MemoryGemMasterInfo> ReadMemoryGems(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterMemoryGemId, row => new MemoryGemMasterInfo(
                row.MasterMemoryGemId,
                row.Rarity,
                row.MasterMemoryGemLevelGroupId,
                row.MemoryGemType,
                row.LimitbreakTargetMemoryGemId,
                row.LimitbreakMaterialMemoryGemId));

    private static Dictionary<int, List<MemoryGemLevelMasterInfo>> ReadMemoryGemLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemLevelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterMemoryGemLevelGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(row => row.Level)
                    .Select(row => new MemoryGemLevelMasterInfo(row.Level, row.RequiredExp, row.Price, row.RefineCost))
                    .ToList());

    private static Dictionary<(int Rarity, int LimitBreakCount), int> ReadMemoryGemMaxLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemLimitBreakRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.Rarity, row.LimitBreakCount), row => row.MaxLevel);

    private static Dictionary<long, QuestCampaignRow> ReadQuestCampaigns(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestCampaignRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterQuestCampaignId);

    private static Dictionary<int, UserLevelRow> ReadUserLevelRows(Stream stream) =>
        JsonSerializer.Deserialize<List<UserLevelRow>>(stream, SerializationOptions)!.ToDictionary(row => row.Level);

    private static Dictionary<long, StaminaItemMasterInfo> ReadStaminaItems(Stream stream) =>
        JsonSerializer.Deserialize<List<StaminaItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterStaminaItemId, row => new StaminaItemMasterInfo(row.MasterStaminaItemId, row.StaminaType, row.Value));

    private static Dictionary<(int StaminaType, int SortOrder), int> ReadStaminaGemPrices(Stream stream) =>
        JsonSerializer.Deserialize<List<StaminaProductRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.StaminaType, row.SortOrder), row => row.Price);

    private static Dictionary<int, int> ReadUserLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<UserLevelRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.Level, row => row.RequiredExp);

    private static Dictionary<long, StatusWaterItemMasterInfo> ReadStatusWaterItems(Stream stream) =>
        JsonSerializer.Deserialize<List<StatusWaterItemMasterInfo>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterStatusWaterItemId);

    private static Dictionary<long, List<int>> ReadStatusWaterLimits(Stream stream) =>
        JsonSerializer.Deserialize<List<StatusWaterLimitRow>>(stream, SerializationOptions)!
            .ToDictionary(
                row => row.MasterCharacterStatusWaterLimitId,
                row => new List<int> { row.Hp, row.Mp, row.PhyAtk, row.PhyDef, row.MagAtk, row.MagDef, row.Luck });

    private static Dictionary<long, LotteryMasterInfo> ReadLotteries(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterLotteryId, row => new LotteryMasterInfo(
                row.MasterLotteryId,
                row.MasterLotteryShopId,
                row.MasterLotteryRateGroupId,
                row.RewardCount,
                row.GemCost,
                row.TicketCost,
                row.LimitDrawCount,
                row.ConsumeItemId,
                row.Point,
                WholeNumberOf(row.ReplaceRateGroupStep),
                LongNumberOf(row.ReplaceRateGroupStepId)));

    private static Dictionary<long, List<LotteryStepMasterInfo>> ReadLotterySteps(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryStepRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLotteryId)
            .ToDictionary(group => group.Key, group => group
                .OrderBy(row => row.Step)
                .Select(row => new LotteryStepMasterInfo(
                    row.MasterLotteryId,
                    row.Step,
                    row.NextStep,
                    row.MasterLotteryRateGroupId,
                    WholeNumberOf(row.ReplaceRateGroupStep),
                    LongNumberOf(row.ReplaceRateGroupStepId),
                    row.RewardCount,
                    row.GemCost,
                    row.TicketCost,
                    row.Point))
                .ToList());

    private static Dictionary<long, ExchangeItemMasterInfo> ReadExchangeItems(Stream stream) =>
        JsonSerializer.Deserialize<List<ExchangeItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterExchangeItemId, row => new ExchangeItemMasterInfo(
                row.MasterExchangeItemId,
                row.ExchangeConsumeType,
                row.ExchangeComsumeItemId,
                row.ExchangeAmount,
                row.MasterRewardGroupId,
                row.ExchangeLimitCount,
                row.ExchangeResetType,
                row.UnlockTargetMasterExchangeItemId));

    private static Dictionary<long, LotteryPointItemRow> ReadLotteryPointItems(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryPointItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterLotteryShopId);

    private static Dictionary<long, LoginBonusRow> ReadLoginBonuses(Stream stream) =>
        JsonSerializer.Deserialize<List<LoginBonusRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterLoginBonusId);

    private static Dictionary<string, ReleaseWindow> ReadReleases(Stream stream) =>
        JsonSerializer.Deserialize<List<ReleaseRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.ReleaseLabel, row => new ReleaseWindow(TimeOf(row.OpenAt), TimeOf(row.CloseAt), row.IsLocal));

    private static DateTime? TimeOf(string? text) =>
        DateTime.TryParseExact(text, "yyyy/M/d H:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;

    private AbyssMasterInfo AbyssOf(AbyssRow row) => new(
        row.MasterAbyssId,
        row.MasterQuestEpisodeId,
        row.TopFloorNumber,
        row.TopSectionNumber,
        row.MaxChallengeCount,
        row.MaxRecoveryChallengeCount,
        row.DefaultCharacterUseCount,
        ReleaseOf(row.ReleaseLabel));

    private static Dictionary<long, AbyssRow> ReadAbysses(Stream stream) =>
        JsonSerializer.Deserialize<List<AbyssRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterAbyssId);

    private static Dictionary<int, int> ReadItemColumnByInt(Stream stream, string idColumn, string column) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .ToDictionary(row => row.GetProperty(idColumn).GetInt32(), row => row.GetProperty(column).GetInt32());

    private List<FloorRewardMasterInfo> FloorRewardsOf(Dictionary<long, List<FloorRewardRow>> rows, long masterQuestEpisodeId) =>
        rows.TryGetValue(masterQuestEpisodeId, out var group)
            ? [.. group.Select(row => new FloorRewardMasterInfo(row.Id, row.MasterRewardGroupId, row.TargetFloor, ReleaseOf(row.ReleaseLabel)))]
            : [];

    private static Dictionary<long, List<FloorRewardRow>> ReadFloorRewards(Stream stream, string idColumn, string groupColumn) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .Select(row => (
                Group: row.GetProperty(groupColumn).GetInt64(),
                Row: new FloorRewardRow(
                    row.GetProperty(idColumn).GetInt64(),
                    row.GetProperty("MasterRewardGroupId").GetInt64(),
                    row.GetProperty("TargetFloor").GetInt32(),
                    row.TryGetProperty("ReleaseLabel", out var label) ? label.GetString() : null)))
            .GroupBy(pair => pair.Group)
            .ToDictionary(group => group.Key, group => group.Select(pair => pair.Row).OrderBy(row => row.TargetFloor).ToList());

    private ReleaseWindow ReleaseOf(string? releaseLabel) =>
        releaseLabel is not null && releases.TryGetValue(releaseLabel, out var release) ? release : ReleaseWindow.Never;

    private LotteryPointItemMasterInfo PointItemOf(LotteryPointItemRow row) =>
        new(
            row.MasterLotteryPointItemId,
            row.MasterLotteryShopId,
            row.MaxLimit,
            row.AutoExchangeRate,
            row.AutoExchangeMasterRewardGroupId,
            string.IsNullOrEmpty(row.AutoExchangeReleaseLabel) ? null : ReleaseOf(row.AutoExchangeReleaseLabel));

    private static int WholeNumberOf(string? text) => int.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : 0;

    private static long LongNumberOf(string? text) => long.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : 0;

    private static Dictionary<long, List<LotteryRateGroup>> ReadRateGroups(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryRateRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLotteryRateGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new LotteryRateGroup(row.MasterLotteryRewardGroupId, row.Rate)).ToList());

    private static Dictionary<long, List<LotteryRewardMasterInfo>> ReadRewards(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryRewardRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLotteryRewardGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new LotteryRewardMasterInfo(
                    row.MasterLotteryRewardId, row.LotteryRewardType, row.LotteryRewardId)).ToList());

    private static Dictionary<long, List<QuestRewardMasterInfo>> ReadQuestRewards(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestRewardRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterRewardGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new QuestRewardMasterInfo(
                    row.MasterRewardId, row.MasterRewardGroupId, row.RewardType, row.RewardItemId, row.Quantity)).ToList());

    private static Dictionary<long, List<LotteryEquipmentMasterInfo>> ReadLotteryEquipments(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryEquipmentRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLotteryEquipmentGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new LotteryEquipmentMasterInfo(
                    row.MasterLotteryEquipmentId,
                    row.Group,
                    row.LotteryEquipmentType,
                    row.MasterLotteryEquipmentSeriesGroupId,
                    row.Rarity,
                    row.AllowedTypes,
                    row.MasterRewardId,
                    row.Rate)).ToList());

    private static Dictionary<long, List<EquipmentMasterInfo>> LoadEquipments(string directory)
    {
        var bySeries = Load("MasterEquipment.json", ReadEquipmentsBySeries, directory);
        var seriesGroups = Load("MasterLotteryEquipmentSeries.json", ReadLotteryEquipmentSeries, directory);

        return seriesGroups.ToDictionary(
            group => group.Key,
            group => group.Value.SelectMany(series => bySeries.GetValueOrDefault(series, [])).ToList());
    }

    private static Dictionary<long, List<EquipmentMasterInfo>> ReadEquipmentsBySeries(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterEquipmentSeriesId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new EquipmentMasterInfo(row.MasterEquipmentId, row.EquipmentType)).ToList());

    private static Dictionary<long, List<long>> ReadLotteryEquipmentSeries(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryEquipmentSeriesRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLotteryEquipmentSeriesGroupId)
            .ToDictionary(group => group.Key, group => group.Select(row => row.MasterEquipmentSeriesId).ToList());

    private static Dictionary<int, List<EquipmentMainOptionMasterInfo>> ReadEquipmentMainOptions(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentMainOptionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.EquipmentType)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new EquipmentMainOptionMasterInfo(
                    row.MasterEquipmentMainOptionId, row.EfficacyType, row.EfficacyValueType, row.EnableDuplicatedWithSubOption)).ToList());

    private static Dictionary<int, List<EquipmentSubOptionMasterInfo>> ReadEquipmentSubOptions(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentSubOptionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.Rarity)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new EquipmentSubOptionMasterInfo(
                    row.MasterEquipmentSubOptionId, row.EfficacyType, row.EfficacyValueType, row.MinValue, row.MaxValue)).ToList());

    private static Dictionary<int, List<EquipmentSubOptionRateMasterInfo>> ReadEquipmentSubOptionRates(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentSubOptionRateRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.Rarity)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new EquipmentSubOptionRateMasterInfo(row.OpenCount, row.Rate)).ToList());

    private static Dictionary<int, EquipmentLevelMasterInfo> ReadEquipmentLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentLevelRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.Level, row => new EquipmentLevelMasterInfo(
                row.Level, row.RequiredExp, row.IsGrowSuboption != 0, row.Price, row.RefineCost));

    private static Dictionary<long, EquipmentExpItemMasterInfo> ReadEquipmentExpItems(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentExpItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterEquipmentExpItemId, row => new EquipmentExpItemMasterInfo(row.MasterEquipmentExpItemId, row.Value));

    private static Dictionary<int, EquipmentSellPriceMasterInfo> ReadEquipmentSellPrices(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentSellPriceRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.Rarity, row => new EquipmentSellPriceMasterInfo(row.Rarity, row.Price, row.BaseExp));

    private static Dictionary<long, int> ReadEquipmentResetGroups(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterEquipmentId, row => row.MasterEquipmentResetGroupId);

    private static Dictionary<(int GroupId, int Rarity), EquipmentResetMasterInfo> ReadEquipmentResets(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentResetRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.MasterEquipmentResetGroupId, row.Rarity), row => new EquipmentResetMasterInfo(row.RequiredItemAmount, row.RequiredLucreValue));

    private static Dictionary<long, int> ReadItemPrices(Stream stream, string idColumn) => ReadItemColumn(stream, idColumn, "Price");

    private static Dictionary<long, int> ReadItemColumn(Stream stream, string idColumn, string column) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .ToDictionary(row => row.GetProperty(idColumn).GetInt64(), row => row.GetProperty(column).GetInt32());

    private static Dictionary<string, long> ReadDefineValues(Stream stream) =>
        JsonSerializer.Deserialize<List<DefineValueRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.DefineName, row => row.Value);

    private static Dictionary<long, long> ReadTutorialRewardGroups(Stream stream) =>
        JsonSerializer.Deserialize<List<TutorialRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterTutorialId, row => row.MasterRewardGroupId);

    private static Dictionary<long, CharacterManaBoardRow> ReadManaBoardsByCharacter(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterManaBoardRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterCharacterId);

    private static Dictionary<long, int> ReadManaBoardPanelGroups(Stream stream) =>
        JsonSerializer.Deserialize<List<ManaBoardRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterManaBoardId, row => row.MasterManaBoardPanelGroupId);

    private static Dictionary<int, List<ManaBoardPanelRow>> ReadManaBoardPanels(Stream stream) =>
        JsonSerializer.Deserialize<List<ManaBoardPanelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterManaBoardPanelGroupId)
            .ToDictionary(group => group.Key, group => group.ToList());

    private static Dictionary<long, List<TreasureChestMasterInfo>> ReadTreasureChests(Stream stream) =>
        JsonSerializer.Deserialize<List<TreasureChestRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterQuestChapterId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new TreasureChestMasterInfo(row.MasterTreasureChestId, row.MasterRewardGroupId)).ToList());

    private static Dictionary<long, QuestDropMasterInfo> ReadQuestDrops(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestDropMasterInfo>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestDropId);

    private static Dictionary<int, List<QuestMissionMasterInfo>> ReadQuestMissions(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestMissionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterQuestMissionGroupId)
            .ToDictionary(group => group.Key, group =>
                group.OrderBy(row => row.Order)
                    .Select(row => new QuestMissionMasterInfo(
                        row.MasterQuestMissionId, row.MissionType, row.RequiredValue, row.MasterRewardGroupId))
                    .ToList());

    private static Dictionary<long, QuestTimeRankMasterInfo> ReadQuestTimeRanks(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestTimeRankMasterInfo>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestTimeRankId);

    private static Dictionary<long, List<LoginBonusContentMasterInfo>> ReadLoginBonusContents(Stream stream) =>
        JsonSerializer.Deserialize<List<LoginBonusContentMasterInfo>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLoginBonusId)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Day).ToList());

    private static Dictionary<long, WeaponMasterInfo> ReadWeapons(Stream stream) =>
        JsonSerializer.Deserialize<List<WeaponRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterWeaponId, row => new WeaponMasterInfo(
                row.MasterWeaponId, row.WeaponType, row.MasterIdentityId, row.CustomWeaponType));

    private sealed record QuestChapterRow
    {
        public long MasterQuestChapterId { get; init; }

        public int ChapterNum { get; init; }

        public long ChapterUnlockValue { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public int Difficulty { get; init; }

        public int MemoryGemUnlockArea { get; init; }

        public int ConsumeStamina { get; init; }

        public int RewardUserExp { get; init; }

        public int RewardUnitExp { get; init; }

        public int RewardGold { get; init; }

        public long FirstClearMasterRewardGroupId { get; init; }

        public long ClearMasterRewardGroupId { get; init; }

        public int MasterQuestMissionGroupId { get; init; }

        public long MasterQuestTimeRankId { get; init; }

        public int CanContinue { get; init; }

        public int MaxContinueCount { get; init; }

        public int ContinueGemAmount { get; init; }
    }

    private sealed record QuestMissionRow
    {
        public long MasterQuestMissionId { get; init; }

        public int MasterQuestMissionGroupId { get; init; }

        public int MissionType { get; init; }

        public int RequiredValue { get; init; }

        public int Order { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record QuestRewardRow
    {
        public long MasterRewardId { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int RewardType { get; init; }

        public long RewardItemId { get; init; }

        public int Quantity { get; init; }
    }

    private sealed record CharacterRow
    {
        public long MasterCharacterId { get; init; }

        public int Rarity { get; init; }

        public long MasterWeaponId { get; init; }

        public int MasterCharacterLevelGroupId { get; init; } = 1;

        public long MasterCharacterStatusWaterLimitId { get; init; }

        public long MasterIdentityId { get; init; }

        public int CharacterType { get; init; } = CharacterMasterInfo.PlayableType;

        public int Attribute { get; init; }

        public long LimitbreakTargetCharacterId { get; init; }

        public long LimitbreakMaterialCharacterId { get; init; }

        public long MasterSellItemLotteryGroupId1 { get; init; }

        public long MasterSellItemLotteryGroupId2 { get; init; }
    }

    private sealed record MissionRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterMissionId { get; init; }

        public int MissionCategory { get; init; }

        public int MissionType { get; init; }

        public int MissionUnlockingType { get; init; }

        public long UnlockingTriggerId { get; init; }

        public int ConditionValueN { get; init; }

        public string? ConditionValueA { get; init; }

        public string? ConditionValueB { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int Point { get; init; }
    }

    private sealed record MissionAchievementRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterMissionAchievementId { get; init; }

        public int FromLevel { get; init; }

        public int ToLevel { get; init; }

        public int RequiredPoint { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record BingoSheetRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterBingoMissionSheetId { get; init; }

        public long GroupId { get; init; }

        public int Index { get; init; }

        public long BingoLineRewardGroupId1 { get; init; }

        public long BingoLineRewardGroupId2 { get; init; }

        public long BingoLineRewardGroupId3 { get; init; }

        public long BingoLineRewardGroupId4 { get; init; }

        public long BingoLineRewardGroupId5 { get; init; }

        public long BingoLineRewardGroupId6 { get; init; }

        public long BingoLineRewardGroupId7 { get; init; }

        public long BingoLineRewardGroupId8 { get; init; }

        public long CompleteRewardGroupId { get; init; }
    }

    private sealed record BingoCellRow
    {
        public long MasterBingoMissionSheetId { get; init; }

        public int Position { get; init; }

        public long MasterMissionId { get; init; }
    }

    private sealed record FixedEquipmentRow
    {
        public long MasterFixedEquipmentId { get; init; }

        public long MasterEquipmentId { get; init; }

        public int Rarity { get; init; }

        public int Level { get; init; }

        public long MasterEquipmentMainOptionId { get; init; }
    }

    private sealed record FixedEquipmentSubOptionRow
    {
        public long MasterFixedEquipmentSubOptionId { get; init; }

        public long MasterFixedEquipmentId { get; init; }

        public long MasterEquipmentSubOptionId { get; init; }

        public int ValueUpCount { get; init; }

        public int Value { get; init; }
    }

    private sealed record SellItemLotteryRow
    {
        public long MasterSellItemLotteryGroupId { get; init; }

        public long MasterRewardId { get; init; }

        public int Rate { get; init; }
    }

    private sealed record CharacterLevelRow
    {
        public int MasterCharacterLevelGroupId { get; init; }

        public int Level { get; init; }

        public int RequiredExp { get; init; }
    }

    private sealed record UserLevelRow
    {
        public int Level { get; init; }

        public int RequiredExp { get; init; }

        public int MaxStamina { get; init; }

        public int MaxStaminaEvent { get; init; }
    }

    private sealed record QuestEpisodeRow
    {
        public long MasterQuestEpisodeId { get; init; }

        public long MasterMemoryGemId { get; init; }

        public int StaminaType { get; init; } = QuestChapterMasterInfo.NormalStaminaType;

        public int EpisodeType { get; init; }
    }

    private sealed record QuestCampaignRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterQuestCampaignId { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public long MasterQuestChapterId { get; init; }

        public int ConsumeStaminaRatio { get; init; } = QuestCampaignMasterInfo.FullRatio;
    }

    private sealed record StaminaItemRow
    {
        public long MasterStaminaItemId { get; init; }

        public int StaminaType { get; init; }

        public int Value { get; init; }
    }

    private sealed record StaminaProductRow
    {
        public int StaminaType { get; init; }

        public int SortOrder { get; init; }

        public int Price { get; init; }
    }

    private sealed record StatusWaterLimitRow
    {
        public long MasterCharacterStatusWaterLimitId { get; init; }

        public int Hp { get; init; }

        public int Mp { get; init; }

        public int PhyAtk { get; init; }

        public int PhyDef { get; init; }

        public int MagAtk { get; init; }

        public int MagDef { get; init; }

        public int Luck { get; init; }
    }

    private sealed record LotteryRow
    {
        public long MasterLotteryId { get; init; }

        public long MasterLotteryShopId { get; init; }

        public long MasterLotteryRateGroupId { get; init; }

        public int RewardCount { get; init; }

        public int GemCost { get; init; }

        public int TicketCost { get; init; }

        public int LimitDrawCount { get; init; }

        public long ConsumeItemId { get; init; }

        public int Point { get; init; }

        public string? ReplaceRateGroupStep { get; init; }

        public string? ReplaceRateGroupStepId { get; init; }
    }

    private sealed record LotteryPointItemRow
    {
        public long MasterLotteryPointItemId { get; init; }

        public long MasterLotteryShopId { get; init; }

        public int MaxLimit { get; init; }

        public int AutoExchangeRate { get; init; }

        public long AutoExchangeMasterRewardGroupId { get; init; }

        public string? AutoExchangeReleaseLabel { get; init; }
    }

    private sealed record LoginBonusRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterLoginBonusId { get; init; }

        public int LoginBonusTargetType { get; init; }

        public int TargetValue { get; init; }

        public int Laps { get; init; }
    }

    private sealed record AbyssRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterAbyssId { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public int TopFloorNumber { get; init; }

        public int TopSectionNumber { get; init; }

        public int MaxChallengeCount { get; init; }

        public int MaxRecoveryChallengeCount { get; init; }

        public int DefaultCharacterUseCount { get; init; }
    }

    private sealed record FloorRewardRow(long Id, long MasterRewardGroupId, int TargetFloor, string? ReleaseLabel);

    private sealed record ReleaseRow
    {
        public string ReleaseLabel { get; init; } = string.Empty;

        public string? OpenAt { get; init; }

        public string? CloseAt { get; init; }

        public bool IsLocal { get; init; }
    }

    private sealed record ExchangeItemRow
    {
        public long MasterExchangeItemId { get; init; }

        public int ExchangeConsumeType { get; init; }

        public long ExchangeComsumeItemId { get; init; }

        public int ExchangeAmount { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int ExchangeLimitCount { get; init; }

        public int ExchangeResetType { get; init; }

        public long UnlockTargetMasterExchangeItemId { get; init; }
    }

    private sealed record LotteryStepRow
    {
        public long MasterLotteryId { get; init; }

        public int Step { get; init; }

        public int NextStep { get; init; }

        public long MasterLotteryRateGroupId { get; init; }

        public string? ReplaceRateGroupStep { get; init; }

        public string? ReplaceRateGroupStepId { get; init; }

        public int RewardCount { get; init; }

        public int GemCost { get; init; }

        public int TicketCost { get; init; }

        public int Point { get; init; }
    }

    private sealed record LotteryRateRow
    {
        public long MasterLotteryRateGroupId { get; init; }

        public long MasterLotteryRewardGroupId { get; init; }

        public int Rate { get; init; }
    }

    private sealed record LotteryRewardRow
    {
        public long MasterLotteryRewardId { get; init; }

        public long MasterLotteryRewardGroupId { get; init; }

        public int LotteryRewardType { get; init; }

        public long LotteryRewardId { get; init; }
    }

    private sealed record LotteryEquipmentRow
    {
        public long MasterLotteryEquipmentId { get; init; }

        public long MasterLotteryEquipmentGroupId { get; init; }

        public int Group { get; init; }

        public int LotteryEquipmentType { get; init; }

        public long MasterLotteryEquipmentSeriesGroupId { get; init; }

        public int Rarity { get; init; }

        public bool IsAll { get; init; }

        public bool IsHead { get; init; }

        public bool IsBody { get; init; }

        public bool IsArm { get; init; }

        public bool IsNecklace { get; init; }

        public bool IsRing { get; init; }

        public bool IsSpecial { get; init; }

        public long MasterRewardId { get; init; }

        public int Rate { get; init; }

        public EquipmentTypes AllowedTypes =>
            (IsAll ? EquipmentTypes.All : EquipmentTypes.None)
            | (IsHead ? EquipmentTypes.Head : EquipmentTypes.None)
            | (IsBody ? EquipmentTypes.Body : EquipmentTypes.None)
            | (IsArm ? EquipmentTypes.Arm : EquipmentTypes.None)
            | (IsNecklace ? EquipmentTypes.Necklace : EquipmentTypes.None)
            | (IsRing ? EquipmentTypes.Ring : EquipmentTypes.None)
            | (IsSpecial ? EquipmentTypes.Special : EquipmentTypes.None);
    }

    private sealed record EquipmentRow
    {
        public long MasterEquipmentId { get; init; }

        public long MasterEquipmentSeriesId { get; init; }

        public int EquipmentType { get; init; }

        public int MasterEquipmentResetGroupId { get; init; }
    }

    private sealed record EquipmentResetRow
    {
        public int MasterEquipmentResetGroupId { get; init; }

        public int Rarity { get; init; }

        public int RequiredItemAmount { get; init; }

        public int RequiredLucreValue { get; init; }
    }

    private sealed record LotteryEquipmentSeriesRow
    {
        public long MasterLotteryEquipmentSeriesGroupId { get; init; }

        public long MasterEquipmentSeriesId { get; init; }
    }

    private sealed record EquipmentMainOptionRow
    {
        public long MasterEquipmentMainOptionId { get; init; }

        public int EquipmentType { get; init; }

        public int EfficacyType { get; init; }

        public int EfficacyValueType { get; init; }

        public bool EnableDuplicatedWithSubOption { get; init; }
    }

    private sealed record EquipmentSubOptionRow
    {
        public long MasterEquipmentSubOptionId { get; init; }

        public int Rarity { get; init; }

        public int EfficacyType { get; init; }

        public int EfficacyValueType { get; init; }

        public int MinValue { get; init; }

        public int MaxValue { get; init; }
    }

    private sealed record EquipmentSubOptionRateRow
    {
        public int Rarity { get; init; }

        public int OpenCount { get; init; }

        public int Rate { get; init; }
    }

    private sealed record MemoryGemRow
    {
        public long MasterMemoryGemId { get; init; }

        public int Rarity { get; init; }

        public int MasterMemoryGemLevelGroupId { get; init; }

        public int MemoryGemType { get; init; }

        public long LimitbreakTargetMemoryGemId { get; init; }

        public long LimitbreakMaterialMemoryGemId { get; init; }
    }

    private sealed record MemoryGemLevelRow
    {
        public int MasterMemoryGemLevelGroupId { get; init; }

        public int Level { get; init; }

        public int RequiredExp { get; init; }

        public int Price { get; init; }

        public int RefineCost { get; init; }
    }

    private sealed record MemoryGemLimitBreakRow
    {
        public int Rarity { get; init; }

        public int LimitBreakCount { get; init; }

        public int MaxLevel { get; init; }
    }

    private sealed record EquipmentLevelRow
    {
        public int Level { get; init; }

        public int RequiredExp { get; init; }

        public int IsGrowSuboption { get; init; }

        public int Price { get; init; }

        public int RefineCost { get; init; }
    }

    private sealed record EquipmentExpItemRow
    {
        public long MasterEquipmentExpItemId { get; init; }

        public int Value { get; init; }
    }

    private sealed record EquipmentSellPriceRow
    {
        public int Rarity { get; init; }

        public int Price { get; init; }

        public int BaseExp { get; init; }
    }

    private sealed record DefineValueRow
    {
        public string DefineName { get; init; } = string.Empty;

        public long Value { get; init; }
    }

    private sealed record TutorialRow
    {
        public long MasterTutorialId { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record CharacterManaBoardRow
    {
        public long MasterCharacterId { get; init; }

        public long MasterManaBoardId { get; init; }

        public int Attribute { get; init; }
    }

    private sealed record ManaBoardRow
    {
        public long MasterManaBoardId { get; init; }

        public int MasterManaBoardPanelGroupId { get; init; }
    }

    private sealed record ManaBoardPanelRow
    {
        public long MasterManaBoardPanelId { get; init; }

        public int MasterManaBoardPanelGroupId { get; init; }

        public int RequiredRarity { get; init; }

        public int RequiredLevel { get; init; }

        public int StatusType { get; init; }

        public int SortOrder { get; init; }

        public int RequiredItemAmount1 { get; init; }

        public int RequiredItemAmount2 { get; init; }

        public int RequiredItemAmount3 { get; init; }

        public int RequiredItemAmount4 { get; init; }

        public IReadOnlyList<Balance> MaterialsFor(int attribute) =>
        [
            .. new Balance[]
            {
                new(ElementMaterialOf(attribute, 1), RequiredItemAmount1),
                new(ElementMaterialOf(attribute, 2), RequiredItemAmount2),
                new(ElementMaterialOf(attribute, 3), RequiredItemAmount3),
                new(CommonManaBoardMaterialId, RequiredItemAmount4),
            }.Where(material => material.Quantity > 0),
        ];

        private static long ElementMaterialOf(int attribute, int grade) =>
            ElementMaterialBaseId + (attribute * ElementMaterialStep) + grade;
    }

    private sealed record TreasureChestRow
    {
        public long MasterTreasureChestId { get; init; }

        public long MasterQuestChapterId { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record WeaponRow
    {
        public long MasterWeaponId { get; init; }

        public int WeaponType { get; init; }

        public long MasterIdentityId { get; init; }

        public int CustomWeaponType { get; init; }
    }
}
