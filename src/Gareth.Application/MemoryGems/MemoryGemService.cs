using Gareth.Application.Players;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.MemoryGems;

internal class MemoryGemService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IMemoryGemService
{
    public async Task<MemoryGemRecord> SetLockAsync(string? userId, string memoryGemId, bool isLocked)
    {
        var player = await playerService.GetAsync(userId);
        var memoryGem = player.SetMemoryGemLock(memoryGemId, isLocked);
        await playerRepository.UpdateAsync(player);

        return memoryGem;
    }

    public async Task<MemoryGemChange> EquipAsync(
        string? userId,
        IReadOnlyList<(string CharacterId, string MemoryGemId)> characters,
        IReadOnlyList<(string MemoryGemId, string CharacterId)> memoryGems)
    {
        var player = await playerService.GetAsync(userId);
        var change = player.EquipMemoryGems(characters, memoryGems);
        await playerRepository.UpdateAsync(player);

        return change;
    }

    public async Task<MemoryGemRefine> RefineAsync(string? userId, string memoryGemId, IReadOnlyCollection<Balance> items)
    {
        var player = await playerService.GetAsync(userId);
        var refine = player.RefineMemoryGem(memoryGemId, items, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return refine;
    }

    public async Task<MemoryGemLimitBreak> LimitBreakAsync(string? userId, string memoryGemId, IReadOnlyCollection<string> materialIds)
    {
        var player = await playerService.GetAsync(userId);
        var limitBreak = player.LimitBreakMemoryGem(memoryGemId, materialIds, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return limitBreak;
    }

    public async Task<MemoryGemSale> SellAsync(string? userId, IReadOnlyCollection<string> memoryGemIds)
    {
        var player = await playerService.GetAsync(userId);
        var sale = player.SellMemoryGems(memoryGemIds, masterDataProvider);

        if (sale.Sold.Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return sale;
    }
}
