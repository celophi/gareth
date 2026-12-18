namespace Gareth.Domain.Providers;

public sealed record EquipmentSubOptionMasterInfo(
    long MasterEquipmentSubOptionId,
    int EfficacyType,
    int EfficacyValueType,
    int MinValue,
    int MaxValue)
{
    public const int PercentValueType = 2;

    private const int PercentValueStep = 10;

    private const int PercentBaseValue = 10_000;

    public int ValueStep => EfficacyValueType == PercentValueType ? PercentValueStep : 1;

    public int BaseValue => EfficacyValueType == PercentValueType ? PercentBaseValue : 0;
}
