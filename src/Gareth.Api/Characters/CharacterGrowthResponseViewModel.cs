using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;

namespace Gareth.Api.Characters;

public sealed record CharacterGrowthResponseViewModel(
    int Code,
    CharacterStructViewModel Character,
    PointStructViewModel Point,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    public static CharacterGrowthResponseViewModel From(CharacterGrowth growth) => new(
        0,
        CharacterStructViewModel.From(growth.Character, growth.Player),
        PointStructViewModel.From(growth.Lucre),
        [.. growth.Missions.Select(MissionStructViewModel.From)]);
}
