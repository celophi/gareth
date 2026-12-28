using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, CharacterMasterInfo> characters = Load("MasterCharacter.json", ReadCharacters, options.Directory);
    private readonly Dictionary<int, List<int>> characterLevels = Load("MasterCharacterLevel.json", ReadCharacterLevels, options.Directory);

    private readonly Dictionary<long, int> characterExpItems = Load(
        "MasterCharacterExpItem.json", stream => ReadItemColumn(stream, "MasterCharacterExpItemId", "Value"), options.Directory);
    private readonly Dictionary<long, StatusWaterItemMasterInfo> statusWaterItems = Load("MasterStatusWaterItem.json", ReadStatusWaterItems, options.Directory);
    private readonly Dictionary<long, List<int>> statusWaterLimits = Load("MasterCharacterStatusWaterLimit.json", ReadStatusWaterLimits, options.Directory);
    private readonly Dictionary<long, WeaponMasterInfo> weapons = Load("MasterWeapon.json", ReadWeapons, options.Directory);

    private readonly Dictionary<int, int> characterSellPrices = Load(
        "MasterCharacterSellPrice.json", stream => ReadItemColumn(stream, "Rarity", "Price").ToDictionary(pair => (int)pair.Key, pair => pair.Value), options.Directory);
    private readonly Dictionary<long, List<SellItemLotteryMasterInfo>> sellItemLotteries = Load("MasterSellItemLottery.json", ReadSellItemLotteries, options.Directory);

    public CharacterMasterInfo GetCharacter(long masterCharacterId) =>
        characters.TryGetValue(masterCharacterId, out var character)
            ? character
            : new CharacterMasterInfo(masterCharacterId, CompanionRarity, 0);

    public IReadOnlyList<int> CharacterLevelExpOf(int masterCharacterLevelGroupId) =>
        characterLevels.TryGetValue(masterCharacterLevelGroupId, out var rows) ? rows : [];

    public int CharacterExpItemValueOf(long masterItemId) => characterExpItems.GetValueOrDefault(masterItemId);

    public StatusWaterItemMasterInfo? FindStatusWaterItem(long masterItemId) => statusWaterItems.GetValueOrDefault(masterItemId);

    public IReadOnlyList<int> StatusWaterLimitOf(long masterCharacterStatusWaterLimitId) =>
        statusWaterLimits.TryGetValue(masterCharacterStatusWaterLimitId, out var limits) ? limits : [];

    public int CharacterSellPriceOf(int rarity) => characterSellPrices.GetValueOrDefault(rarity);

    public IReadOnlyList<SellItemLotteryMasterInfo> SellItemLotteryOf(long masterSellItemLotteryGroupId) =>
        sellItemLotteries.TryGetValue(masterSellItemLotteryGroupId, out var rows) ? rows : [];

    public int WeaponTypeOf(long masterWeaponId) =>
        weapons.TryGetValue(masterWeaponId, out var weapon) ? weapon.WeaponType : LanceWeaponType;

    public WeaponMasterInfo? FindWeapon(long masterWeaponId) => weapons.GetValueOrDefault(masterWeaponId);

    public IEnumerable<int> WeaponTypes() => weaponLevels.Keys.Union(weapons.Values.Select(weapon => weapon.WeaponType)).Order();

    private const int LanceWeaponType = 8;

    private const int CompanionRarity = 3;

    private static Dictionary<long, CharacterMasterInfo> ReadCharacters(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterCharacterId, row => new CharacterMasterInfo(
                row.MasterCharacterId, row.Rarity, row.MasterWeaponId, row.MasterCharacterLevelGroupId, row.MasterCharacterStatusWaterLimitId,
                row.MasterIdentityId)
            {
                CharacterType = row.CharacterType,
                Attribute = row.Attribute,
                MasterCharacterStatusId = row.MasterCharacterStatusId,
                MasterCharacterAwakingStatusId = row.MasterCharacterAwakingStatusId,
                LimitbreakTargetCharacterId = row.LimitbreakTargetCharacterId,
                LimitbreakMaterialCharacterId = row.LimitbreakMaterialCharacterId,
                MasterSellItemLotteryGroupId1 = row.MasterSellItemLotteryGroupId1,
                MasterSellItemLotteryGroupId2 = row.MasterSellItemLotteryGroupId2,
            });

    private static Dictionary<int, List<int>> ReadCharacterLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterLevelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterCharacterLevelGroupId)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Level).Select(row => row.RequiredExp).ToList());

    private static Dictionary<long, List<SellItemLotteryMasterInfo>> ReadSellItemLotteries(Stream stream) =>
        JsonSerializer.Deserialize<List<SellItemLotteryRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterSellItemLotteryGroupId)
            .ToDictionary(group => group.Key, group => group.Select(row => new SellItemLotteryMasterInfo(row.MasterRewardId, row.Rate)).ToList());

    private static Dictionary<long, StatusWaterItemMasterInfo> ReadStatusWaterItems(Stream stream) =>
        JsonSerializer.Deserialize<List<StatusWaterItemMasterInfo>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterStatusWaterItemId);

    private static Dictionary<long, List<int>> ReadStatusWaterLimits(Stream stream) =>
        JsonSerializer.Deserialize<List<StatusWaterLimitRow>>(stream, SerializationOptions)!
            .ToDictionary(
                row => row.MasterCharacterStatusWaterLimitId,
                row => new List<int> { row.Hp, row.Mp, row.PhyAtk, row.PhyDef, row.MagAtk, row.MagDef, row.Luck });

    private static Dictionary<long, WeaponMasterInfo> ReadWeapons(Stream stream) =>
        JsonSerializer.Deserialize<List<WeaponRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterWeaponId, row => new WeaponMasterInfo(
                row.MasterWeaponId, row.WeaponType, row.MasterIdentityId, row.CustomWeaponType));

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

        public long MasterCharacterStatusId { get; init; }

        public long MasterCharacterAwakingStatusId { get; init; }

        public long LimitbreakTargetCharacterId { get; init; }

        public long LimitbreakMaterialCharacterId { get; init; }

        public long MasterSellItemLotteryGroupId1 { get; init; }

        public long MasterSellItemLotteryGroupId2 { get; init; }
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

    private sealed record WeaponRow
    {
        public long MasterWeaponId { get; init; }

        public int WeaponType { get; init; }

        public long MasterIdentityId { get; init; }

        public int CustomWeaponType { get; init; }
    }
}
