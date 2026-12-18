namespace Gareth.Domain.Providers;

public sealed record EquipmentMainOptionMasterInfo(
    long MasterEquipmentMainOptionId,
    int EfficacyType,
    int EfficacyValueType,
    bool EnableDuplicatedWithSubOption)
{
    public bool AllowsBeside(EquipmentSubOptionMasterInfo subOption) =>
        EnableDuplicatedWithSubOption
        || subOption.EfficacyType != EfficacyType
        || subOption.EfficacyValueType != EfficacyValueType;
}
