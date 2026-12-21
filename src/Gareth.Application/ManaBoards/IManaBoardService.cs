using Gareth.Domain.ManaBoards;
using Gareth.Domain.Players;

namespace Gareth.Application.ManaBoards;

public interface IManaBoardService
{
    Task<ManaBoardUnlock> UnlockAsync(UserId userId, string characterId, IReadOnlyCollection<long> masterManaBoardPanelIds, bool useGem);
}
