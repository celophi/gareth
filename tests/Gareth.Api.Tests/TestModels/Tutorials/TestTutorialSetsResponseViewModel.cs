using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Tutorials;

public sealed record TestTutorialSetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestTutorialViewModel> UpdatedTutorials { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
