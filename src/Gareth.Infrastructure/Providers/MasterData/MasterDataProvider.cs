using System.Text.Json;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed class MasterDataProvider(MasterDataOptions options) : IMasterDataProvider
{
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
    private readonly Dictionary<long, int> itemPrices = ItemTables
        .SelectMany(table => Load($"{table}.json", stream => ReadItemPrices(stream, $"{table}Id"), options.Directory))
        .ToDictionary();
    private readonly Dictionary<string, long> defineValues = Load("MasterDefineValue.json", ReadDefineValues, options.Directory);
    private readonly Dictionary<long, long> tutorialRewardGroups = Load("MasterTutorial.json", ReadTutorialRewardGroups, options.Directory);
    private readonly Dictionary<long, List<TreasureChestMasterInfo>> treasureChests = Load("MasterTreasureChest.json", ReadTreasureChests, options.Directory);
    private readonly Dictionary<long, QuestDropMasterInfo> questDrops = Load("MasterQuestDrop.json", ReadQuestDrops, options.Directory);
    private readonly Dictionary<long, int> weaponTypes = Load("MasterWeapon.json", ReadWeaponTypes, options.Directory);

    public QuestChapterMasterInfo GetQuestChapter(long masterQuestChapterId) =>
        questChapters.TryGetValue(masterQuestChapterId, out var chapter)
            ? chapter
            : new QuestChapterMasterInfo(masterQuestChapterId, 0, 0, 0, 0, 0, 0, 0);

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

    public IReadOnlyList<QuestRewardMasterInfo> TutorialRewardsOf(long masterTutorialId) =>
        tutorialRewardGroups.TryGetValue(masterTutorialId, out var rewardGroup) ? QuestRewardsOf(rewardGroup) : [];

    public IReadOnlyList<TreasureChestMasterInfo> TreasureChestsOf(long masterQuestChapterId) =>
        treasureChests.TryGetValue(masterQuestChapterId, out var rows) ? rows : [];

    public IReadOnlyList<QuestDropMasterInfo> QuestDropsOf(long masterQuestDropGroupId) =>
        QuestDropGroups.TryGetValue(masterQuestDropGroupId, out var rows) ? rows : [];

    public QuestDropMasterInfo? FindQuestDrop(long masterQuestDropId) =>
        questDrops.TryGetValue(masterQuestDropId, out var drop) ? drop : null;

    public QuestRewardMasterInfo? FindReward(long masterRewardId) =>
        RewardsById.TryGetValue(masterRewardId, out var reward) ? reward : null;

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

    public int ItemPriceOf(long masterItemId) => itemPrices.GetValueOrDefault(masterItemId);

    public long DefineValueOf(string defineName) => defineValues.GetValueOrDefault(defineName);

    private Dictionary<long, QuestRewardMasterInfo> RewardsById =>
        rewardsById ??= questRewards.Values.SelectMany(rows => rows).ToDictionary(row => row.MasterRewardId);

    private Dictionary<long, QuestRewardMasterInfo>? rewardsById;

    private Dictionary<long, List<QuestDropMasterInfo>> QuestDropGroups =>
        questDropGroups ??= questDrops.Values
            .GroupBy(drop => drop.MasterQuestDropGroupId)
            .ToDictionary(group => group.Key, group => group.ToList());

    private Dictionary<long, List<QuestDropMasterInfo>>? questDropGroups;

    public int WeaponTypeOf(long masterWeaponId) =>
        weaponTypes.TryGetValue(masterWeaponId, out var weaponType) ? weaponType : LanceWeaponType;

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
                row.ClearMasterRewardGroupId));

    private static Dictionary<long, CharacterMasterInfo> ReadCharacters(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterCharacterId, row => new CharacterMasterInfo(
                row.MasterCharacterId, row.Rarity, row.MasterWeaponId));

    private static Dictionary<long, LotteryMasterInfo> ReadLotteries(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterLotteryId, row => new LotteryMasterInfo(
                row.MasterLotteryId,
                row.MasterLotteryShopId,
                row.MasterLotteryRateGroupId,
                row.RewardCount,
                row.GemCost,
                row.TicketCost,
                row.LimitDrawCount));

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

    private static Dictionary<long, int> ReadItemPrices(Stream stream, string idColumn) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .ToDictionary(row => row.GetProperty(idColumn).GetInt64(), row => row.GetProperty("Price").GetInt32());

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

    private static Dictionary<long, int> ReadWeaponTypes(Stream stream) =>
        JsonSerializer.Deserialize<List<WeaponRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterWeaponId, row => row.WeaponType);

    private sealed record QuestChapterRow
    {
        public long MasterQuestChapterId { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public int ConsumeStamina { get; init; }

        public int RewardUserExp { get; init; }

        public int RewardUnitExp { get; init; }

        public int RewardGold { get; init; }

        public long FirstClearMasterRewardGroupId { get; init; }

        public long ClearMasterRewardGroupId { get; init; }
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
    }
}
