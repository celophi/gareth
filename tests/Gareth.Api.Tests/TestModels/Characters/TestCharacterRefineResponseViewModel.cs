using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Characters;

public sealed record TestCharacterRefineResponseViewModel
{
    public required int Code { get; init; }

    public required TestCharacterViewModel Character { get; init; }

    public required IReadOnlyList<TestItemViewModel> Items { get; init; }

    public required int SuccessStatus { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
