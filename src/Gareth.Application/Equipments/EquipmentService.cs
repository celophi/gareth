using Gareth.Application.Players;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Equipments;

internal class EquipmentService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    IEquipmentSubOptionService subOptionService,
    TimeProvider timeProvider) : IEquipmentService
{
    public Task<EquipmentChange> EquipAsync(string? userId, string characterId, IReadOnlyCollection<string> equipmentIds) =>
        playerChanges.ApplyAsync(userId, player => player.Equip(characterId, equipmentIds));

    public Task<EquipmentChange> SetWearersAsync(string? userId, IReadOnlyDictionary<string, string> characterIdsByEquipmentId) =>
        playerChanges.ApplyAsync(userId, player => player.SetWearers(characterIdsByEquipmentId));

    public Task<EquipmentRecord> SetLockAsync(string? userId, string equipmentId, bool isLocked) =>
        playerChanges.ApplyAsync(userId, player => player.SetEquipmentLock(equipmentId, isLocked));

    public Task<EquipmentUpgrade> UpgradeAsync(string? userId, string equipmentId, IReadOnlyCollection<Balance> stones) =>
        playerChanges.ApplyAsync(userId, player => player.UpgradeEquipment(equipmentId, stones, masterDataProvider, subOptionService, timeProvider.GetUtcNow()));

    public Task<EquipmentSale> SellAsync(string? userId, IReadOnlyCollection<string> equipmentIds) =>
        playerChanges.ApplyAsync(userId, player => player.SellEquipments(equipmentIds, masterDataProvider), sale => sale.Sold.Count > 0);

    public Task<EquipmentReset> ResetAsync(string? userId, string equipmentId) =>
        playerChanges.ApplyAsync(userId, player => player.ResetEquipment(equipmentId, masterDataProvider, subOptionService));
}
