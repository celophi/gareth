namespace Gareth.Api.Tests.TestModels.MemoryGems;

public sealed record TestMemoryGemEquipRequestViewModel
{
    public List<TestMemoryGemEquipCharacterViewModel>? Characters { get; set; }

    public List<TestMemoryGemEquipGemViewModel>? MemoryGems { get; set; }

    public string? Hdr { get; set; }
}
