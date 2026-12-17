namespace Gareth.Domain.ManaBoards;

public interface IManaBoardService
{
    Task<ManaBoardUnlock> UnlockAsync(string? userId, string characterId, IReadOnlyCollection<long> masterManaBoardPanelIds, bool useGem);
}
