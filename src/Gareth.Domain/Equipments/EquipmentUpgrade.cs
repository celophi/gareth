using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;

namespace Gareth.Domain.Equipments;

public sealed record EquipmentUpgrade(
    EquipmentRecord Equipment,
    IReadOnlyList<EquipmentSubOption> ImprovedSubOptions,
    IReadOnlyList<Balance> Items,
    Balance Lucre) : IReportsMissions<EquipmentUpgrade>
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public EquipmentUpgrade WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
