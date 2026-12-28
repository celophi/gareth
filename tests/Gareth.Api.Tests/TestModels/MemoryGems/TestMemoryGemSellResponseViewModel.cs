using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.MemoryGems;

public sealed record TestMemoryGemSellResponseViewModel
{
    public required int Code { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
