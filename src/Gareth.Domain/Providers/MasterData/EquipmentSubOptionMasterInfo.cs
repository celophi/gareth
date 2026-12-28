namespace Gareth.Domain.Providers.MasterData;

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

    private const int HighPercentOfRange = 90;

    public int ValueStep => EfficacyValueType == PercentValueType ? PercentValueStep : 1;

    public int BaseValue => EfficacyValueType == PercentValueType ? PercentBaseValue : 0;

    public bool IsHigh(int value) => (value - MinValue) * 100 >= (MaxValue - MinValue) * HighPercentOfRange;
}
