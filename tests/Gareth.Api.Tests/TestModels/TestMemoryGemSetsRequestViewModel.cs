namespace Gareth.Api.Tests.TestModels;

public sealed record TestMemoryGemSetsRequestViewModel
{
    public string? MemoryGemId { get; set; }

    public bool? IsLocked { get; set; }

    public string? Hdr { get; set; }
}
