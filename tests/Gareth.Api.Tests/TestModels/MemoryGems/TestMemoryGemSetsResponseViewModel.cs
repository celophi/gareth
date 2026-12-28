using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.MemoryGems;

public sealed record TestMemoryGemSetsResponseViewModel
{
    public required int Code { get; init; }

    public required TestMemoryGemViewModel MemoryGem { get; init; }
}
