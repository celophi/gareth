using Gareth.Domain.Characters;

namespace Gareth.Domain.MemoryGems;

public sealed record MemoryGemChange(IReadOnlyList<CharacterView> Characters, IReadOnlyList<MemoryGemRecord> MemoryGems);
