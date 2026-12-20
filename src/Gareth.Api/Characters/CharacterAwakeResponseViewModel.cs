using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;

namespace Gareth.Api.Characters;

public sealed record CharacterAwakeResponseViewModel(
    int Code,
    CharacterStructViewModel Character,
    PointStructViewModel Point,
    ItemStructViewModel Item,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    public static CharacterAwakeResponseViewModel From(CharacterGrowth growth) => new(
        0,
        CharacterStructViewModel.From(growth.Character, growth.Player),
        PointStructViewModel.From(growth.Lucre),
        ItemStructViewModel.From(growth.Items[0]),
        [.. growth.Missions.Select(MissionStructViewModel.From)]);
}
