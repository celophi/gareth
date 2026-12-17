using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Equipments;

namespace Gareth.Api.Characters;

public sealed record CharacterEquipResponseViewModel(
    int Code,
    IReadOnlyList<CharacterStructViewModel> Characters,
    IReadOnlyList<EquipmentStructViewModel> Equipments,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    public static CharacterEquipResponseViewModel From(EquipmentChange change) => new(
        0,
        [.. change.Characters.Select(character => CharacterStructViewModel.From(
            character, change.Player.EquipmentIdsOf(character.CharacterId)))],
        [.. change.Equipments.Select(EquipmentStructViewModel.From)],
        []);
}
