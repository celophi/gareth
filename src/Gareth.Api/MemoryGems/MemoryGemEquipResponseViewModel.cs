using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.MemoryGems;

namespace Gareth.Api.MemoryGems;

public sealed record MemoryGemEquipResponseViewModel(
    int Code,
    IReadOnlyList<CharacterStructViewModel> Characters,
    IReadOnlyList<MemoryGemStructViewModel> MemoryGems)
{
    public static MemoryGemEquipResponseViewModel From(MemoryGemChange change) => new(
        0,
        [.. change.Characters.Select(character => CharacterStructViewModel.From(character, change.Player))],
        [.. change.MemoryGems.Select(MemoryGemStructViewModel.From)]);
}
