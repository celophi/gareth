using Gareth.Domain.Inventories;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public ManaBoardUnlock UnlockManaBoardPanels(
        string characterId,
        IReadOnlyCollection<long> masterManaBoardPanelIds,
        IReadOnlyList<ManaBoardPanelMasterInfo> board,
        bool useGem,
        IMasterDataProvider masterDataProvider)
    {
        var character = CharacterOf(characterId);
        int? gems = null;
        List<ManaBoardPanelMasterInfo> requested =
            [.. board.Where(panel => masterManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId))];

        if (requested.Count == 0 || requested.Count != masterManaBoardPanelIds.Distinct().Count())
        {
            throw new GameException(GameErrorType.ManaBoardPanelInvalid);
        }

        List<ManaBoardPanelMasterInfo> locked =
            [.. requested.Where(panel => !character.ManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId))];

        if (locked.Count > 0)
        {
            List<long> unlockedPanelIds = [.. character.ManaBoardPanelIds.Union(locked.Select(panel => panel.MasterManaBoardPanelId))];
            EnsureCanUnlock(character, unlockedPanelIds, board, locked);

            var materials = locked.SelectMany(panel => panel.Materials).ToList();

            if (useGem)
            {
                gems = SpendGems(GemPriceOfShortage(materials, masterDataProvider), $"Making up the materials for character {characterId}'s panels");
                Items.Use(materials);
            }
            else if (!Items.TrySpend(materials))
            {
                throw new GameException(GameErrorType.ItemsInsufficient);
            }

            _manaBoards[characterId] = unlockedPanelIds;
        }

        return new ManaBoardUnlock(
            this,
            CharacterOf(characterId),
            [.. requested.SelectMany(panel => panel.Materials).Select(material => material.MasterId).Distinct().Select(Items.Of)],
            [.. locked.Select(panel => panel.MasterManaBoardPanelId)],
            gems);
    }

    private int GemPriceOfShortage(IEnumerable<Balance> materials, IMasterDataProvider masterDataProvider) =>
        materials
            .GroupBy(material => material.MasterId)
            .Sum(group => Math.Max(0, group.Sum(material => material.Quantity) - Items.Of(group.Key).Quantity)
                * masterDataProvider.ManaBoardItemGemPriceOf(group.Key));

    private static void EnsureCanUnlock(
        CharacterRecord character,
        IReadOnlyCollection<long> unlockedPanelIds,
        IReadOnlyList<ManaBoardPanelMasterInfo> board,
        IReadOnlyList<ManaBoardPanelMasterInfo> panels)
    {
        if (panels.Any(panel => panel.RequiredLevel > character.Level || panel.RequiredRarity > character.Rarity))
        {
            throw new GameException(GameErrorType.ManaBoardPanelUnavailable);
        }

        var isChainBroken = panels.Any(panel => board.Any(earlier =>
            earlier.StatusType == panel.StatusType
            && earlier.SortOrder < panel.SortOrder
            && !unlockedPanelIds.Contains(earlier.MasterManaBoardPanelId)));

        if (isChainBroken)
        {
            throw new GameException(GameErrorType.ManaBoardPanelUnavailable);
        }
    }
}
