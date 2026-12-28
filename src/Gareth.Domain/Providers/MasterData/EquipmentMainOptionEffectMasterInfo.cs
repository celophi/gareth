namespace Gareth.Domain.Providers.MasterData;

public sealed record EquipmentMainOptionEffectMasterInfo(
    int GroupId,
    int Rarity,
    int EfficacyType,
    int EfficacyValueType,
    int DefaultValue,
    int UpValue,
    int MaxValue);
