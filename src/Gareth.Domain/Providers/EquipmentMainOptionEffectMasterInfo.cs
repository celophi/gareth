namespace Gareth.Domain.Providers;

public sealed record EquipmentMainOptionEffectMasterInfo(
    int GroupId,
    int Rarity,
    int EfficacyType,
    int EfficacyValueType,
    int DefaultValue,
    int UpValue,
    int MaxValue);
