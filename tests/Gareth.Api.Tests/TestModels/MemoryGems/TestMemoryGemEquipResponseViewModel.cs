using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.MemoryGems;

public sealed record TestMemoryGemEquipResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestCharacterViewModel> Characters { get; init; }

    public required IReadOnlyList<TestMemoryGemViewModel> MemoryGems { get; init; }
}
