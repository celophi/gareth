using Gareth.Domain.Inventories;

namespace Gareth.Domain.Equipments;

public sealed record EquipmentUpgrade(
    EquipmentRecord Equipment,
    IReadOnlyList<EquipmentSubOption> ImprovedSubOptions,
    IReadOnlyList<Balance> Items,
    Balance Lucre);
