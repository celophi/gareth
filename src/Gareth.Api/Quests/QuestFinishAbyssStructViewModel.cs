namespace Gareth.Api.Quests;

public sealed record QuestFinishAbyssStructViewModel(
    AbyssStructViewModel? Abyss = null,
    IReadOnlyList<object>? AbyssCharacters = null)
{
    public IReadOnlyList<object> AbyssCharacters { get; init; } = AbyssCharacters ?? [];
}
