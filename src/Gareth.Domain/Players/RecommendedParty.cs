namespace Gareth.Domain.Players;

public sealed record RecommendedParty(Party Party, IReadOnlyList<CharacterRecord> Characters);
