using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Domain.Characters;

public sealed record CharacterRefine(Player Player, CharacterRecord Character, IReadOnlyList<Balance> Items);
