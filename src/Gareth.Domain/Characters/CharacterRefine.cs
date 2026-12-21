using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;

namespace Gareth.Domain.Characters;

public sealed record CharacterRefine(CharacterView Character, IReadOnlyList<Balance> Items) : IReportsMissions<CharacterRefine>
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public CharacterRefine WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
