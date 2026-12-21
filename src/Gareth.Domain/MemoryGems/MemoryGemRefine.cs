using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;

namespace Gareth.Domain.MemoryGems;

public sealed record MemoryGemRefine(MemoryGemRecord MemoryGem, IReadOnlyList<Balance> Items, Balance Lucre) : IReportsMissions<MemoryGemRefine>
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public MemoryGemRefine WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
