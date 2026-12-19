using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;

namespace Gareth.Api.Characters;

public sealed record CharacterRefineResponseViewModel(
    int Code,
    CharacterStructViewModel Character,
    IReadOnlyList<ItemStructViewModel> Items,
    int SuccessStatus,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    public static CharacterRefineResponseViewModel From(CharacterRefine refine) => new(
        0,
        CharacterStructViewModel.From(refine.Character, refine.Player.EquipmentIdsOf(refine.Character.CharacterId)),
        [.. refine.Items.Select(ItemStructViewModel.From)],
        0,
        []);
}
