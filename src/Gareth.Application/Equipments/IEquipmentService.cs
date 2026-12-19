using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;

namespace Gareth.Application.Equipments;

public interface IEquipmentService
{
    Task<EquipmentChange> EquipAsync(string? userId, string characterId, IReadOnlyCollection<string> equipmentIds);

    Task<EquipmentChange> SetWearersAsync(string? userId, IReadOnlyDictionary<string, string> characterIdsByEquipmentId);

    Task<EquipmentRecord> SetLockAsync(string? userId, string equipmentId, bool isLocked);

    Task<EquipmentUpgrade> UpgradeAsync(string? userId, string equipmentId, IReadOnlyCollection<Balance> stones);

    Task<EquipmentSale> SellAsync(string? userId, IReadOnlyCollection<string> equipmentIds);

    Task<EquipmentReset> ResetAsync(string? userId, string equipmentId);
}
