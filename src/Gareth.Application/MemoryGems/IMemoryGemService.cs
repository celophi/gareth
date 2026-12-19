using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;

namespace Gareth.Application.MemoryGems;

public interface IMemoryGemService
{
    Task<MemoryGemRecord> SetLockAsync(string? userId, string memoryGemId, bool isLocked);

    Task<MemoryGemChange> EquipAsync(
        string? userId,
        IReadOnlyList<(string CharacterId, string MemoryGemId)> characters,
        IReadOnlyList<(string MemoryGemId, string CharacterId)> memoryGems);

    Task<MemoryGemRefine> RefineAsync(string? userId, string memoryGemId, IReadOnlyCollection<Balance> items);

    Task<MemoryGemLimitBreak> LimitBreakAsync(string? userId, string memoryGemId, IReadOnlyCollection<string> materialIds);

    Task<MemoryGemSale> SellAsync(string? userId, IReadOnlyCollection<string> memoryGemIds);
}
