using System.Text.Json;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed class MasterDataProvider(MasterDataOptions options) : IMasterDataProvider
{
    private static readonly JsonSerializerOptions SerializationOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly Dictionary<long, QuestChapterMasterInfo> questChapters = Load("MasterQuestChapter.json", ReadQuestChapters, options.Directory);
    private readonly Dictionary<long, CharacterMasterInfo> characters = Load("MasterCharacter.json", ReadCharacters, options.Directory);
    private readonly Dictionary<long, LotteryMasterInfo> lotteries = Load("MasterLottery.json", ReadLotteries, options.Directory);
    private readonly Dictionary<long, List<LotteryRateGroup>> rateGroups = Load("MasterLotteryRate.json", ReadRateGroups, options.Directory);
    private readonly Dictionary<long, List<LotteryRewardMasterInfo>> rewards = Load("MasterLotteryReward.json", ReadRewards, options.Directory);
    private readonly Dictionary<long, List<QuestRewardMasterInfo>> questRewards = Load("MasterReward.json", ReadQuestRewards, options.Directory);
    private readonly Dictionary<long, List<LotteryEquipmentMasterInfo>> lotteryEquipments = Load("MasterLotteryEquipment.json", ReadLotteryEquipments, options.Directory);
    private readonly Dictionary<long, int> weaponTypes = Load("MasterWeapon.json", ReadWeaponTypes, options.Directory);

    public QuestChapterMasterInfo GetQuestChapter(long masterQuestChapterId) =>
        questChapters.TryGetValue(masterQuestChapterId, out var chapter)
            ? chapter
            : new QuestChapterMasterInfo(masterQuestChapterId, 0, 0, 0, 0, 0, 0, 0);

    public CharacterMasterInfo GetCharacter(long masterCharacterId) =>
        characters.TryGetValue(masterCharacterId, out var character)
            ? character
            : new CharacterMasterInfo(masterCharacterId, CompanionRarity, 0);

    public LotteryMasterInfo? FindLottery(long masterLotteryId) =>
        lotteries.TryGetValue(masterLotteryId, out var lottery) ? lottery : null;

    public IReadOnlyList<LotteryRateGroup> RateGroupsOf(long masterLotteryRateGroupId) =>
        rateGroups.TryGetValue(masterLotteryRateGroupId, out var groups) ? groups : [];

    public IReadOnlyList<LotteryRewardMasterInfo> RewardsOf(long masterLotteryRewardGroupId) =>
        rewards.TryGetValue(masterLotteryRewardGroupId, out var rows) ? rows : [];

    public IReadOnlyList<QuestRewardMasterInfo> QuestRewardsOf(long masterRewardGroupId) =>
        questRewards.TryGetValue(masterRewardGroupId, out var rows) ? rows : [];

    public QuestRewardMasterInfo? FindReward(long masterRewardId) =>
        RewardsById.TryGetValue(masterRewardId, out var reward) ? reward : null;

    public IReadOnlyList<LotteryEquipmentMasterInfo> LotteryEquipmentsOf(long masterLotteryEquipmentGroupId) =>
        lotteryEquipments.TryGetValue(masterLotteryEquipmentGroupId, out var rows) ? rows : [];

    private Dictionary<long, QuestRewardMasterInfo> RewardsById =>
        rewardsById ??= questRewards.Values.SelectMany(rows => rows).ToDictionary(row => row.MasterRewardId);

    private Dictionary<long, QuestRewardMasterInfo>? rewardsById;

    public int WeaponTypeOf(long masterWeaponId) =>
        weaponTypes.TryGetValue(masterWeaponId, out var weaponType) ? weaponType : LanceWeaponType;

    private const int LanceWeaponType = 8;

    private const int CompanionRarity = 3;

    private static Dictionary<TKey, TValue> Load<TKey, TValue>(
        string fileName,
        Func<Stream, Dictionary<TKey, TValue>> read,
        string directory)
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
                    row.MasterLotteryEquipmentId, row.Group, row.LotteryEquipmentType, row.MasterRewardId, row.Rate)).ToList());

    private static Dictionary<long, int> ReadWeaponTypes(Stream stream) =>
        JsonSerializer.Deserialize<List<WeaponRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterWeaponId, row => row.WeaponType);

    private static string TablesDirectory = string.Empty;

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

        public long MasterRewardId { get; init; }

        public int Rate { get; init; }
    }

    private sealed record WeaponRow
    {
        public long MasterWeaponId { get; init; }

        public int WeaponType { get; init; }
    }
}
