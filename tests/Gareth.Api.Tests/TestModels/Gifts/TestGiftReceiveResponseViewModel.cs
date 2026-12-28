using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Gifts;

public sealed record TestGiftReceiveResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestGiftViewModel> Gifts { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
