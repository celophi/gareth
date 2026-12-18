using Gareth.Application.Players;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.ManaBoards;

internal class ManaBoardService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider) : IManaBoardService
{
    public async Task<ManaBoardUnlock> UnlockAsync(
        string? userId, string characterId, IReadOnlyCollection<long> masterManaBoardPanelIds, bool useGem)
    {
        if (useGem)
        {
            throw new GameException(GameErrorType.GemsNotSupported);
        }

        var player = await playerService.GetAsync(userId);
        var board = masterDataProvider.ManaBoardPanelsOf(player.CharacterOf(characterId).MasterCharacterId);
        var unlock = player.UnlockManaBoardPanels(characterId, masterManaBoardPanelIds, board);

        if (unlock.UnlockedPanelIds.Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return unlock;
    }
}
