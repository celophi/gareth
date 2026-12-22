using Gareth.Domain.Friends;
using Gareth.Domain.SharedKernel;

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

    public IReadOnlyList<HelperUse> HelperUses => _helperLog.Uses;

    public int HelperUsesOf(AccountNumber friend, DateTimeOffset now) => _helperLog.UsesOf(friend, now, Region);

    public void UseHelpers(IEnumerable<AccountNumber> friends, DateTimeOffset now) => _helperLog.Record(friends, now, Region);

    public FriendCount CountFriends(int count)
    {
        _friendCount = count;
        RecordMissions();

        return new FriendCount(count);
    }
}
