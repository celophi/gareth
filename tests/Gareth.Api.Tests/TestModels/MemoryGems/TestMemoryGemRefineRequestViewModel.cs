using Gareth.Api.Tests.TestModels.Equipments;

namespace Gareth.Api.Tests.TestModels.MemoryGems;

public sealed record TestMemoryGemRefineRequestViewModel
{
    public string? MemoryGemId { get; set; }

    public List<TestEquipmentRefineItemRequestViewModel>? Items { get; set; }

    public string? Hdr { get; set; }
}
