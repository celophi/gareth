namespace Gareth.Domain.Providers;

public sealed record FixedEquipmentMasterInfo(
    long MasterFixedEquipmentId,
    long MasterEquipmentId,
    int Rarity,
    int Level,
    long MasterEquipmentMainOptionId,
    IReadOnlyList<FixedEquipmentSubOptionMasterInfo> SubOptions);
