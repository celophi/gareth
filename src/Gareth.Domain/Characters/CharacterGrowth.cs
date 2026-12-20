using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;

namespace Gareth.Domain.Characters;

public sealed record CharacterGrowth(Player Player, CharacterRecord Character, Balance Lucre, IReadOnlyList<Balance> Items)
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];
}
