using Gareth.Domain.ManaBoards;

namespace Gareth.Application.ManaBoards;

public interface IManaBoardService
{
    Task<ManaBoardUnlock> UnlockAsync(string? userId, string characterId, IReadOnlyCollection<long> masterManaBoardPanelIds, bool useGem);
}
