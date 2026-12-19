using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.MemoryGems;

namespace Gareth.Api.MemoryGems;

public sealed record MemoryGemLimitBreakResponseViewModel(
    int Code,
    MemoryGemStructViewModel MemoryGem,
    PointStructViewModel Point,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    public static MemoryGemLimitBreakResponseViewModel From(MemoryGemLimitBreak limitBreak) => new(
        0,
        MemoryGemStructViewModel.From(limitBreak.MemoryGem),
        PointStructViewModel.From(limitBreak.Lucre),
        [.. limitBreak.Missions.Select(MissionStructViewModel.From)]);
}
