using Gareth.Domain.Characters;

namespace Gareth.Domain.Parties;

public sealed record RecommendedParty(Party Party, IReadOnlyList<CharacterRecord> Characters);
