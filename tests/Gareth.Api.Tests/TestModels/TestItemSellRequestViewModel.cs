namespace Gareth.Api.Tests.TestModels;

public sealed record TestItemSellRequestViewModel
{
    public TestEquipmentRefineItemRequestViewModel? Item { get; set; }

    public string? Hdr { get; set; }
}
