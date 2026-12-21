using Gareth.Domain.Players;

namespace Gareth.Domain.Rankings;

public sealed record RankingEntrant(
    long UserId,
    string Name,
    UserRank UserRank,
    long FavoriteMasterCharacterId,
    DateTimeOffset RegisteredAt,
    RankingRun Run);
