using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;

namespace Gareth.Domain.MemoryGems;

public sealed record MemoryGemLimitBreak(MemoryGemRecord MemoryGem, IReadOnlyList<MemoryGemRecord> Materials, Balance Lucre)
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];
}
