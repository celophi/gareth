using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Application.Equipments;

public interface IEquipmentService
{
    Task<EquipmentChange> EquipAsync(UserId userId, string characterId, IReadOnlyCollection<string> equipmentIds);

    Task<EquipmentChange> SetWearersAsync(UserId userId, IReadOnlyDictionary<string, string> characterIdsByEquipmentId);

    Task<EquipmentRecord> SetLockAsync(UserId userId, string equipmentId, bool isLocked);

    Task<EquipmentUpgrade> UpgradeAsync(UserId userId, string equipmentId, IReadOnlyCollection<Balance> stones);

    Task<EquipmentSale> SellAsync(UserId userId, IReadOnlyCollection<string> equipmentIds);

    Task<EquipmentReset> ResetAsync(UserId userId, string equipmentId);
}
