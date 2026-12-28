using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartyRecommendResponseViewModel
{
    public required int Code { get; init; }

    public required TestPartyViewModel Party { get; init; }

    public required IReadOnlyList<TestCharacterViewModel> Characters { get; init; }

    public required IReadOnlyList<TestMemoryGemViewModel> MemoryGems { get; init; }
}
