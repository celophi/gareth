using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;

namespace Gareth.Api.Characters;

public sealed record CharacterSetsResponseViewModel(int Code, IReadOnlyList<CharacterStructViewModel> Characters)
{
    public static CharacterSetsResponseViewModel From(CharacterSet set) => new(
        0,
        [.. set.Characters.Select(character => CharacterStructViewModel.From(character, set.Player.EquipmentIdsOf(character.CharacterId)))]);
}
