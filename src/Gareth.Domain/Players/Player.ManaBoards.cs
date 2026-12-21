using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;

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
                gems = _wallet.SpendGems(GemPriceOfShortage(materials, masterDataProvider), $"Making up the materials for character {characterId}'s panels");
                _wallet.UseItems(materials);
            }
            else
            {
                _wallet.SpendItems(materials);
            }

            _roster.UnlockPanels(character, locked);
        }

        return new ManaBoardUnlock(
            this,
            CharacterOf(characterId),
            [.. requested.SelectMany(panel => panel.Materials).Select(material => material.MasterId).Distinct().Select(Items.Of)],
            [.. locked.Select(panel => panel.MasterManaBoardPanelId)],
            gems)
        {
            Missions = TrackMissions(
                [
                    new MissionCount(MissionTypes.RefineManaBoard, locked.Count),
                    new MissionCount(
                        MissionTypes.RefineManaBoardCharacter, locked.Count, mission => mission.ConditionA == character.MasterCharacterId),
                ],
                masterDataProvider,
                now),
        };
    }

    private int GemPriceOfShortage(IEnumerable<Balance> materials, IMasterDataProvider masterDataProvider) =>
        materials
            .GroupBy(material => material.MasterId)
            .Sum(group => Math.Max(0, group.Sum(material => material.Quantity) - Items.Of(group.Key).Quantity)
                * masterDataProvider.ManaBoardItemGemPriceOf(group.Key));
}
