using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestFinishAbyssViewModel
{
    public required TestAbyssViewModel? Abyss { get; init; }

    public required IReadOnlyList<TestAbyssCharacterViewModel> AbyssCharacters { get; init; }
}
