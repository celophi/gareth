namespace Gareth.Api.Tests.TestModels;

public record TestItemSellRequestViewModel
{
    public TestEquipmentRefineItemRequestViewModel? Item { get; set; }

    public string? Hdr { get; set; }
}
