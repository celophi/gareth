using Gareth.Domain.Characters;
using Gareth.Domain.Missions;

namespace Gareth.Domain.Equipments;

public sealed record EquipmentChange(
    IReadOnlyList<CharacterView> Characters,
    IReadOnlyList<EquipmentRecord> Equipments) : IReportsMissions<EquipmentChange>
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public EquipmentChange WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
