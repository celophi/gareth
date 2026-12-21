using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Abysses;

namespace Gareth.Api.Quests;

public sealed record QuestFinishAbyssStructViewModel(
    AbyssStructViewModel? Abyss = null,
    IReadOnlyList<AbyssCharacterStructViewModel>? AbyssCharacters = null)
{
    public IReadOnlyList<AbyssCharacterStructViewModel> AbyssCharacters { get; init; } = AbyssCharacters ?? [];

    public static QuestFinishAbyssStructViewModel From(AbyssRecord? abyss) =>
        abyss is null ? new() : new(AbyssStructViewModel.From(abyss), AbyssCharacterStructViewModel.Of(abyss));
}
