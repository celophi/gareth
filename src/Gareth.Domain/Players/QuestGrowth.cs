using Gareth.Domain.Characters;

namespace Gareth.Domain.Players;

internal sealed record QuestGrowth(int UserExp, int UnitExp, IReadOnlyList<CharacterRecord> Characters, BondGrowth Bonds);
