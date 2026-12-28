namespace Gareth.Domain.Providers.MasterData;

public sealed record EquipmentMainOptionMasterInfo(
    long MasterEquipmentMainOptionId,
    int EfficacyType,
    int EfficacyValueType,
    bool EnableDuplicatedWithSubOption)
{
    public int MasterEquipmentMainOptionEffectGroupId { get; init; }

    public int MainOptionStatusGroupId { get; init; }

    public bool AllowsBeside(EquipmentSubOptionMasterInfo subOption) =>
        EnableDuplicatedWithSubOption
        || subOption.EfficacyType != EfficacyType
        || subOption.EfficacyValueType != EfficacyValueType;
}
