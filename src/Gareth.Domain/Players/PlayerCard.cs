using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed record PlayerCard(
    AccountNumber Number,
    string Name,
    UserRank Rank,
    long FavoriteMasterCharacterId,
    long MasterUserTitleId,
    DateTimeOffset RegisteredAt,
    DateTimeOffset LastSeenAt)
{
    public UserId UserId => UserId.For(Number);
}
