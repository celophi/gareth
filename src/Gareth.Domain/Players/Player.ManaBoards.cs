using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public ManaBoardUnlock UnlockManaBoardPanels(
        string characterId,
        IReadOnlyCollection<long> masterManaBoardPanelIds,
        IReadOnlyList<ManaBoardPanelMasterInfo> board,
        bool useGem,
        IMasterDataProvider masterDataProvider,
        DateTimeOffset now)
    {
        var character = CharacterOf(characterId);
        int? gems = null;
        var requested = Roster.RequestedPanels(masterManaBoardPanelIds, board);
        var locked = Roster.LockedPanels(character, requested, board);

        if (locked.Count > 0)
        {
            var materials = locked.SelectMany(panel => panel.Materials).ToList();

            if (useGem)
            {
                gems = _wallet.SpendGems(
                    GemPriceOfShortage(materials, masterDataProvider),
                    "Materials for mana board panels",
                    $"Making up the materials for character {characterId}'s panels",
                    now);
                _wallet.UseItems(materials);
            }
            else
            {
                _wallet.SpendItems(materials);
            }

            _roster.UnlockPanels(character, locked);
        }

        RecordMissions(
            new MissionCount(MissionTypes.RefineManaBoard, locked.Count),
            new MissionCount(MissionTypes.RefineManaBoardCharacter, locked.Count, mission => mission.ConditionA == character.MasterCharacterId));

        return new ManaBoardUnlock(
            ViewOf(CharacterOf(characterId)),
            [.. requested.SelectMany(panel => panel.Materials).Select(material => material.MasterId).Distinct().Select(Items.Of)],
            [.. locked.Select(panel => panel.MasterManaBoardPanelId)],
            gems);
    }

    private int GemPriceOfShortage(IEnumerable<Balance> materials, IMasterDataProvider masterDataProvider) =>
        materials
            .GroupBy(material => material.MasterId)
            .Sum(group => Math.Max(0, group.Sum(material => material.Quantity) - Items.Of(group.Key).Quantity)
                * masterDataProvider.ManaBoardItemGemPriceOf(group.Key));
}
