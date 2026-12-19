using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.ManaBoards;

namespace Gareth.Api.Characters;

public sealed record CharacterManaBoardRefineResponseViewModel(
    int Code,
    CharacterStructViewModel Character,
    IReadOnlyList<ItemStructViewModel> Items,
    GemStructViewModel? Gem,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    public static CharacterManaBoardRefineResponseViewModel From(ManaBoardUnlock unlock) => new(
        0,
        CharacterStructViewModel.From(unlock.Character, unlock.Player.EquipmentIdsOf(unlock.Character.CharacterId)),
        [.. unlock.Items.Select(ItemStructViewModel.From)],
        GemStructViewModel.BalanceOf(unlock.Gems).SingleOrDefault(),
        []);
}
