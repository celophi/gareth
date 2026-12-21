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
}
