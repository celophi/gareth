using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Players;

namespace Gareth.Application.MemoryGems;

public interface IMemoryGemService
{
    Task<MemoryGemRecord> SetLockAsync(UserId userId, string memoryGemId, bool isLocked);

    Task<MemoryGemChange> EquipAsync(
        UserId userId,
        IReadOnlyList<(string CharacterId, string MemoryGemId)> characters,
        IReadOnlyList<(string MemoryGemId, string CharacterId)> memoryGems);

    Task<MemoryGemRefine> RefineAsync(UserId userId, string memoryGemId, IReadOnlyCollection<Balance> items);

    Task<MemoryGemLimitBreak> LimitBreakAsync(UserId userId, string memoryGemId, IReadOnlyCollection<string> materialIds);

    Task<MemoryGemSale> SellAsync(UserId userId, IReadOnlyCollection<string> memoryGemIds);
}
