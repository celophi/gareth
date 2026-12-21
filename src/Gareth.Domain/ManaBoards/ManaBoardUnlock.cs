using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;

namespace Gareth.Domain.ManaBoards;

public sealed record ManaBoardUnlock(
    CharacterView Character,
    IReadOnlyList<Balance> Items,
    IReadOnlyList<long> UnlockedPanelIds,
    int? Gems) : IReportsMissions<ManaBoardUnlock>
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public ManaBoardUnlock WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
