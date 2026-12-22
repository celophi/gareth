namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public PlayerCard Card => new(
        Number,
        Profile.Name,
        Rank,
        Profile.FavoriteMasterCharacterId,
        _partyBook.SelectedTitleId,
        RegisteredAt,
        MissionsSeenAt ?? RegisteredAt);

    public FriendCount CountFriends(int count)
    {
        _friendCount = count;
        RecordMissions();

        return new FriendCount(count);
    }
}
