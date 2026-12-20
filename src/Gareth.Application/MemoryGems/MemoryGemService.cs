using Gareth.Application.Players;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.MemoryGems;

internal class MemoryGemService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IMemoryGemService
{
    public Task<MemoryGemRecord> SetLockAsync(string? userId, string memoryGemId, bool isLocked) =>
        playerChanges.ApplyAsync(userId, player => player.SetMemoryGemLock(memoryGemId, isLocked));

    public Task<MemoryGemChange> EquipAsync(
        string? userId,
        IReadOnlyList<(string CharacterId, string MemoryGemId)> characters,
        IReadOnlyList<(string MemoryGemId, string CharacterId)> memoryGems) =>
        playerChanges.ApplyAsync(userId, player => player.EquipMemoryGems(characters, memoryGems));

    public Task<MemoryGemRefine> RefineAsync(string? userId, string memoryGemId, IReadOnlyCollection<Balance> items) =>
        playerChanges.ApplyAsync(userId, player => player.RefineMemoryGem(memoryGemId, items, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<MemoryGemLimitBreak> LimitBreakAsync(string? userId, string memoryGemId, IReadOnlyCollection<string> materialIds) =>
        playerChanges.ApplyAsync(userId, player => player.LimitBreakMemoryGem(memoryGemId, materialIds, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<MemoryGemSale> SellAsync(string? userId, IReadOnlyCollection<string> memoryGemIds) =>
        playerChanges.ApplyAsync(userId, player => player.SellMemoryGems(memoryGemIds, masterDataProvider), sale => sale.Sold.Count > 0);
}
