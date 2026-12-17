using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.ManaBoards;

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
        var character = player.CharacterOf(characterId);
        var board = masterDataProvider.ManaBoardPanelsOf(character.MasterCharacterId);
        List<ManaBoardPanelMasterInfo> requested = [.. board.Where(panel => masterManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId))];

        if (requested.Count == 0 || requested.Count != masterManaBoardPanelIds.Distinct().Count())
        {
            throw new GameException(GameErrorType.ManaBoardPanelInvalid);
        }

        List<ManaBoardPanelMasterInfo> locked =
            [.. requested.Where(panel => !character.ManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId))];

        if (locked.Count > 0)
        {
            var unlocked = player.UnlockManaBoardPanels(characterId, locked.Select(panel => panel.MasterManaBoardPanelId));
            EnsureAllowed(unlocked, board, locked);

            if (!player.Items.TrySpend(locked.SelectMany(panel => panel.Materials)))
            {
                throw new GameException(GameErrorType.ItemsInsufficient);
            }

            await playerRepository.UpdateAsync(player);
        }

        return new ManaBoardUnlock(
            player,
            player.CharacterOf(characterId),
            [.. requested.SelectMany(panel => panel.Materials).Select(material => material.MasterId).Distinct().Select(player.Items.Of)]);
    }

    private static void EnsureAllowed(
        CharacterRecord character, IReadOnlyList<ManaBoardPanelMasterInfo> board, List<ManaBoardPanelMasterInfo> panels)
    {
        if (panels.Any(panel => panel.RequiredLevel > character.Level || panel.RequiredRarity > character.Rarity))
        {
            throw new GameException(GameErrorType.ManaBoardPanelUnavailable);
        }

        var isChainBroken = panels.Any(panel => board.Any(earlier =>
            earlier.StatusType == panel.StatusType
            && earlier.SortOrder < panel.SortOrder
            && !character.ManaBoardPanelIds.Contains(earlier.MasterManaBoardPanelId)));

        if (isChainBroken)
        {
            throw new GameException(GameErrorType.ManaBoardPanelUnavailable);
        }
    }
}
