using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;

namespace Gareth.Domain.Characters;

public sealed record CharacterGrowth(CharacterView Character, Balance Lucre, IReadOnlyList<Balance> Items) : IReportsMissions<CharacterGrowth>
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public CharacterGrowth WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
