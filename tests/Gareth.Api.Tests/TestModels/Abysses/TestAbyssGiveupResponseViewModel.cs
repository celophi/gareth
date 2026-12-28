using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Abysses;

public sealed record TestAbyssGiveupResponseViewModel
{
    public required int Code { get; init; }

    public required TestAbyssViewModel Abyss { get; init; }

    public required IReadOnlyList<TestAbyssCharacterViewModel> AbyssCharacters { get; init; }
}
