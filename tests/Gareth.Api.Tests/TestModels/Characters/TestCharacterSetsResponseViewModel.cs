using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Characters;

public sealed record TestCharacterSetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestCharacterViewModel> Characters { get; init; }
}
