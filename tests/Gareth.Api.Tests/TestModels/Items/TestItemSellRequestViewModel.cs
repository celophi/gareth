using Gareth.Api.Tests.TestModels.Equipments;

namespace Gareth.Api.Tests.TestModels.Items;

public sealed record TestItemSellRequestViewModel
{
    public TestEquipmentRefineItemRequestViewModel? Item { get; set; }

    public string? Hdr { get; set; }
}
