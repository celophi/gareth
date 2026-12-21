using Gareth.Domain.Gifts;
using Gareth.Domain.Staminas;

namespace Gareth.Domain.Players;

public sealed record UserStatus(
    PlayerProfile Profile,
    UserRank Rank,
    Stamina Stamina,
    Stamina EventStamina,
    int PartyId,
    int MultiPartyId,
    DateTimeOffset RegisteredAt,
    PossessionExtensions? Extensions = null);
