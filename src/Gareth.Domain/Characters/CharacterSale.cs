using Gareth.Domain.Players;

namespace Gareth.Domain.Characters;

public sealed record CharacterSale(IReadOnlyList<CharacterRecord> Sold, GrantedRewards Granted);
