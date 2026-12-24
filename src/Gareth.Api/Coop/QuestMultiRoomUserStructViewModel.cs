using Gareth.Domain.Coop;

namespace Gareth.Api.Coop;

public sealed record QuestMultiRoomUserStructViewModel(
    long UserId,
    string UserName,
    int UserLevel,
    string UserComment,
    long MasterUserTitleId,
    long MasterCharacterId,
    int CharacterRarity,
    bool IsHost,
    int GuestNumber,
    bool IsFriend,
    bool ExistsFriendApplication)
{
    public static QuestMultiRoomUserStructViewModel From(CoopMate mate) => new(
        mate.Card.UserId.Value,
        mate.Card.Name,
        mate.Card.Rank.Level,
        string.Empty,
        mate.Card.MasterUserTitleId,
        mate.MasterCharacterId,
        mate.CharacterRarity,
        mate.IsHost,
        mate.Seat,
        mate.IsFriend,
        mate.HasApplication);
}
