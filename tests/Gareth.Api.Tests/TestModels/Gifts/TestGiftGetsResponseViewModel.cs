using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Gifts;

public sealed record TestGiftGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestGiftViewModel> Gifts { get; init; }
}
