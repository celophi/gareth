namespace Gareth.Api.Tests.TestModels;

public sealed record TestMemoryGemLimitBreakRequestViewModel
{
    public string? MemoryGemId { get; set; }

    public List<string>? MemoryGemIds { get; set; }

    public string? Hdr { get; set; }
}
