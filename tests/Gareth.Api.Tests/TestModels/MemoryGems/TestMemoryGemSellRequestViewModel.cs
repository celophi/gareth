namespace Gareth.Api.Tests.TestModels.MemoryGems;

public sealed record TestMemoryGemSellRequestViewModel
{
    public List<string>? MemoryGemIds { get; set; }

    public string? Hdr { get; set; }
}
