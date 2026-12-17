using Gareth.Domain.Inventories;

namespace Gareth.Domain.Equipments;

public sealed record EquipmentSale(IReadOnlyList<Balance> Items, Balance Lucre);
