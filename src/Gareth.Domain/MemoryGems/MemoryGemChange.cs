using Gareth.Domain.Characters;
using Gareth.Domain.Players;

namespace Gareth.Domain.MemoryGems;

public sealed record MemoryGemChange(Player Player, IReadOnlyList<CharacterRecord> Characters, IReadOnlyList<MemoryGemRecord> MemoryGems);
