using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Characters;

public sealed record TestCharacterGrowthResponseViewModel
{
    public required int Code { get; init; }

    public required TestCharacterViewModel Character { get; init; }

    public required TestPointViewModel Point { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
