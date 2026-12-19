using Gareth.Domain.Players;

namespace Gareth.Domain.Characters;

public sealed record CharacterSet(Player Player, IReadOnlyList<CharacterRecord> Characters);
