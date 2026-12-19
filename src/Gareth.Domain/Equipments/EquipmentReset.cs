using Gareth.Domain.Inventories;

namespace Gareth.Domain.Equipments;

public sealed record EquipmentReset(EquipmentRecord Equipment, Balance Hammers, Balance Lucre);
