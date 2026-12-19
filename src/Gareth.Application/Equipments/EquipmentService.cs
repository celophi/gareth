using Gareth.Application.Players;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Equipments;

internal class EquipmentService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    IEquipmentSubOptionService subOptionService,
    TimeProvider timeProvider) : IEquipmentService
{
    public async Task<EquipmentChange> EquipAsync(string? userId, string characterId, IReadOnlyCollection<string> equipmentIds)
    {
        var player = await playerService.GetAsync(userId);
        var change = player.Equip(characterId, equipmentIds);
        await playerRepository.UpdateAsync(player);

        return change;
    }

    public async Task<EquipmentChange> SetWearersAsync(string? userId, IReadOnlyDictionary<string, string> characterIdsByEquipmentId)
    {
        var player = await playerService.GetAsync(userId);
        var change = player.SetWearers(characterIdsByEquipmentId);
        await playerRepository.UpdateAsync(player);

        return change;
    }

    public async Task<EquipmentRecord> SetLockAsync(string? userId, string equipmentId, bool isLocked)
    {
        var player = await playerService.GetAsync(userId);
        var equipment = player.SetEquipmentLock(equipmentId, isLocked);
        await playerRepository.UpdateAsync(player);

        return equipment;
    }

    public async Task<EquipmentUpgrade> UpgradeAsync(string? userId, string equipmentId, IReadOnlyCollection<Balance> stones)
    {
        var player = await playerService.GetAsync(userId);
        var upgrade = player.UpgradeEquipment(equipmentId, stones, masterDataProvider, subOptionService, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return upgrade;
    }

    public async Task<EquipmentSale> SellAsync(string? userId, IReadOnlyCollection<string> equipmentIds)
    {
        var player = await playerService.GetAsync(userId);
        var sale = player.SellEquipments(equipmentIds, masterDataProvider);

        if (sale.Sold.Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return sale;
    }

    public async Task<EquipmentReset> ResetAsync(string? userId, string equipmentId)
    {
        var player = await playerService.GetAsync(userId);
        var reset = player.ResetEquipment(equipmentId, masterDataProvider, subOptionService);
        await playerRepository.UpdateAsync(player);

        return reset;
    }
}
