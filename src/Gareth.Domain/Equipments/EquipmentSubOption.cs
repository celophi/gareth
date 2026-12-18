namespace Gareth.Domain.Equipments;

public sealed record EquipmentSubOption(
    long MasterEquipmentSubOptionId,
    int Value,
    int ValueUpCount,
    bool IsDefault,
    bool IsHighStatus);
