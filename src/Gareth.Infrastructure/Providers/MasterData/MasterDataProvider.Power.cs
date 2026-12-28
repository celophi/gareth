using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, CharacterStatusMasterInfo> characterStatuses =
        Load("MasterCharacterStatus.json", ReadCharacterStatuses, options.Directory);
    private readonly Dictionary<long, CombatStats> characterAwakingStatuses =
        Load("MasterCharacterAwakingStatus.json", ReadCharacterAwakingStatuses, options.Directory);
    private readonly Dictionary<long, MemoryGemStatusMasterInfo> memoryGemStatuses =
        Load("MasterMemoryGemStatus.json", ReadMemoryGemStatuses, options.Directory);
    private readonly Dictionary<(int Rarity, int Level), CombatStats> memoryGemRarityStatuses =
        Load("MasterMemoryGemRarityStatus.json", ReadMemoryGemRarityStatuses, options.Directory);
    private readonly Dictionary<(int GroupId, int Rarity), EquipmentMainOptionEffectMasterInfo> equipmentMainOptionEffects =
        Load("MasterEquipmentMainOptionEffect.json", ReadEquipmentMainOptionEffects, options.Directory);
    private readonly Dictionary<(int GroupId, int Level), int> equipmentMainOptionStatuses =
        Load("MasterEquipmentMainOptionStatus.json", ReadEquipmentMainOptionStatuses, options.Directory);

    public CharacterStatusMasterInfo? FindCharacterStatus(long masterCharacterStatusId) =>
        characterStatuses.GetValueOrDefault(masterCharacterStatusId);

    public CombatStats? FindCharacterAwakingStatus(long masterCharacterAwakingStatusId) =>
        characterAwakingStatuses.GetValueOrDefault(masterCharacterAwakingStatusId);

    public MemoryGemStatusMasterInfo? FindMemoryGemStatus(long masterMemoryGemStatusId) =>
        memoryGemStatuses.GetValueOrDefault(masterMemoryGemStatusId);

    public CombatStats? FindMemoryGemRarityStatus(int rarity, int level) =>
        memoryGemRarityStatuses
            .Where(entry => entry.Key.Rarity == rarity && entry.Key.Level <= level)
            .OrderByDescending(entry => entry.Key.Level)
            .Select(entry => entry.Value)
            .FirstOrDefault();

    public EquipmentMainOptionEffectMasterInfo? FindEquipmentMainOptionEffect(int groupId, int rarity) =>
        equipmentMainOptionEffects.GetValueOrDefault((groupId, rarity));

    public int FindEquipmentMainOptionStatus(int groupId, int level) =>
        equipmentMainOptionStatuses.GetValueOrDefault((groupId, level));

    private static Dictionary<long, CharacterStatusMasterInfo> ReadCharacterStatuses(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterStatusRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterCharacterStatusId,
                row => new CharacterStatusMasterInfo(row.MasterCharacterStatusId, row.Min, row.Max, row.LimitbreakMax));

    private static Dictionary<long, CombatStats> ReadCharacterAwakingStatuses(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterAwakingStatusRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterCharacterAwakingStatusId, row => row.Max);

    private static Dictionary<long, MemoryGemStatusMasterInfo> ReadMemoryGemStatuses(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemStatusRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterMemoryGemStatusId,
                row => new MemoryGemStatusMasterInfo(row.MasterMemoryGemStatusId, row.Min, row.Max));

    private static Dictionary<(int Rarity, int Level), CombatStats> ReadMemoryGemRarityStatuses(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemRarityStatusRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.Rarity, row.Level), row => row.Status);

    private static Dictionary<(int GroupId, int Rarity), EquipmentMainOptionEffectMasterInfo> ReadEquipmentMainOptionEffects(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentMainOptionEffectRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.MasterEquipmentMainOptionEffectGroupId, row.Rarity),
                row => new EquipmentMainOptionEffectMasterInfo(
                    row.MasterEquipmentMainOptionEffectGroupId, row.Rarity, row.EfficacyType, row.EfficacyValueType,
                    row.DefaultValue, row.UpValue, row.MaxValue));

    private static Dictionary<(int GroupId, int Level), int> ReadEquipmentMainOptionStatuses(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentMainOptionStatusRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.GroupId, row.Level), row => row.Value);

    private sealed record CharacterStatusRow
    {
        public long MasterCharacterStatusId { get; init; }
        public int MinHp { get; init; }
        public int MinMp { get; init; }
        public int MinPhyAtk { get; init; }
        public int MinPhyDef { get; init; }
        public int MinMagAtk { get; init; }
        public int MinMagDef { get; init; }
        public int MinLuck { get; init; }
        public int MaxHp { get; init; }
        public int MaxMp { get; init; }
        public int MaxPhyAtk { get; init; }
        public int MaxPhyDef { get; init; }
        public int MaxMagAtk { get; init; }
        public int MaxMagDef { get; init; }
        public int MaxLuck { get; init; }
        public int LimitbreakMaxHp { get; init; }
        public int LimitbreakMaxMp { get; init; }
        public int LimitbreakMaxPhyAtk { get; init; }
        public int LimitbreakMaxPhyDef { get; init; }
        public int LimitbreakMaxMagAtk { get; init; }
        public int LimitbreakMaxMagDef { get; init; }
        public int LimitbreakMaxLuck { get; init; }

        public CombatStats Min => new(MinHp, MinMp, MinPhyAtk, MinPhyDef, MinMagAtk, MinMagDef, MinLuck);

        public CombatStats Max => new(MaxHp, MaxMp, MaxPhyAtk, MaxPhyDef, MaxMagAtk, MaxMagDef, MaxLuck);

        public CombatStats LimitbreakMax => new(
            LimitbreakMaxHp, LimitbreakMaxMp, LimitbreakMaxPhyAtk, LimitbreakMaxPhyDef,
            LimitbreakMaxMagAtk, LimitbreakMaxMagDef, LimitbreakMaxLuck);
    }

    private sealed record CharacterAwakingStatusRow
    {
        public long MasterCharacterAwakingStatusId { get; init; }
        public int MaxHp { get; init; }
        public int MaxMp { get; init; }
        public int MaxPhyAtk { get; init; }
        public int MaxPhyDef { get; init; }
        public int MaxMagAtk { get; init; }
        public int MaxMagDef { get; init; }
        public int MaxLuck { get; init; }

        public CombatStats Max => new(MaxHp, MaxMp, MaxPhyAtk, MaxPhyDef, MaxMagAtk, MaxMagDef, MaxLuck);
    }

    private sealed record MemoryGemStatusRow
    {
        public long MasterMemoryGemStatusId { get; init; }
        public int MinHp { get; init; }
        public int MinMp { get; init; }
        public int MinPhyAtk { get; init; }
        public int MinPhyDef { get; init; }
        public int MinMagAtk { get; init; }
        public int MinMagDef { get; init; }
        public int MinLuck { get; init; }
        public int MaxHp { get; init; }
        public int MaxMp { get; init; }
        public int MaxPhyAtk { get; init; }
        public int MaxPhyDef { get; init; }
        public int MaxMagAtk { get; init; }
        public int MaxMagDef { get; init; }
        public int MaxLuck { get; init; }

        public CombatStats Min => new(MinHp, MinMp, MinPhyAtk, MinPhyDef, MinMagAtk, MinMagDef, MinLuck);

        public CombatStats Max => new(MaxHp, MaxMp, MaxPhyAtk, MaxPhyDef, MaxMagAtk, MaxMagDef, MaxLuck);
    }

    private sealed record MemoryGemRarityStatusRow
    {
        public int Rarity { get; init; }
        public int Level { get; init; }
        public int Hp { get; init; }
        public int Mp { get; init; }
        public int PhyAtk { get; init; }
        public int PhyDef { get; init; }
        public int MagAtk { get; init; }
        public int MagDef { get; init; }
        public int Luck { get; init; }

        public CombatStats Status => new(Hp, Mp, PhyAtk, PhyDef, MagAtk, MagDef, Luck);
    }

    private sealed record EquipmentMainOptionEffectRow
    {
        public int MasterEquipmentMainOptionEffectGroupId { get; init; }
        public int Rarity { get; init; }
        public int EfficacyType { get; init; }
        public int EfficacyValueType { get; init; }
        public int DefaultValue { get; init; }
        public int UpValue { get; init; }
        public int MaxValue { get; init; }
    }

    private sealed record EquipmentMainOptionStatusRow
    {
        public int GroupId { get; init; }
        public int Level { get; init; }
        public int Value { get; init; }
    }
}
