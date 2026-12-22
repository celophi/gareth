using Gareth.Domain.Players;
using Gareth.Domain.Rankings;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record UserProfileStructViewModel(
    long UserId,
    string Name,
    UserRankStructViewModel Rank,
    long FavoriteMasterCharacterId,
    long MasterUserTitleId,
    GameTime LoginAt,
    GameTime RegisteredAt,
    GameTime LastUpdatedAt)
{
    public static UserProfileStructViewModel From(RankingEntrant entrant) => new(
        entrant.UserId,
        entrant.Name,
        new UserRankStructViewModel(entrant.UserRank.Exp, entrant.UserRank.Level),
        entrant.FavoriteMasterCharacterId,
        0,
        GameTime.Of(entrant.Run.AchievedAt),
        GameTime.Of(entrant.RegisteredAt),
        GameTime.Of(entrant.Run.AchievedAt));

    public static UserProfileStructViewModel From(PlayerCard card) => new(
        card.UserId.Value,
        card.Name,
        new UserRankStructViewModel(card.Rank.Exp, card.Rank.Level),
        card.FavoriteMasterCharacterId,
        card.MasterUserTitleId,
        GameTime.Of(card.LastSeenAt),
        GameTime.Of(card.RegisteredAt),
        GameTime.Of(card.LastSeenAt));
}
