using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.MemoryGems;

public sealed record TestMemoryGemLimitBreakResponseViewModel
{
    public required int Code { get; init; }

    public required TestMemoryGemViewModel MemoryGem { get; init; }

    public required TestPointViewModel Point { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
