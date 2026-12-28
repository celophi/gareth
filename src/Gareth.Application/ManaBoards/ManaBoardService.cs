using Gareth.Application.Players;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Application.ManaBoards;

internal class ManaBoardService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IManaBoardService
{
    public Task<ManaBoardUnlock> UnlockAsync(
        UserId userId, string characterId, IReadOnlyCollection<long> masterManaBoardPanelIds, bool useGem) =>
        playerChanges.ApplyAsync(
            userId,
            player =>
            {
                var board = masterDataProvider.ManaBoardPanelsOf(player.CharacterOf(characterId).MasterCharacterId);

                return player.UnlockManaBoardPanels(
                    characterId, masterManaBoardPanelIds, board, useGem, masterDataProvider, timeProvider.GetUtcNow());
            },
            unlock => unlock.UnlockedPanelIds.Count > 0);
}
