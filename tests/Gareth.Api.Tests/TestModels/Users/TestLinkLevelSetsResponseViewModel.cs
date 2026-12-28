using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestLinkLevelSetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestLinkLevelViewModel> UpdatedLinkLevels { get; init; }
}
