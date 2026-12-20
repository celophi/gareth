using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.MemoryGems;

namespace Gareth.Api.MemoryGems;

public sealed record MemoryGemRefineResponseViewModel(
    int Code,
    MemoryGemStructViewModel MemoryGem,
    IReadOnlyList<ItemStructViewModel> Items,
    PointStructViewModel Point,
    int SuccessStatus,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    private const int NormalSuccess = 0;

    public static MemoryGemRefineResponseViewModel From(MemoryGemRefine refine) => new(
        0,
        MemoryGemStructViewModel.From(refine.MemoryGem),
        [.. refine.Items.Select(ItemStructViewModel.From)],
        PointStructViewModel.From(refine.Lucre),
        NormalSuccess,
        [.. refine.Missions.Select(MissionStructViewModel.From)]);
}
