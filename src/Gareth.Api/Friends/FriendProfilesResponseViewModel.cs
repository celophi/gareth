using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Players;

namespace Gareth.Api.Friends;

public sealed record FriendProfilesResponseViewModel(int Code, IReadOnlyList<UserProfileStructViewModel> UserProfiles)
{
    public static FriendProfilesResponseViewModel From(IReadOnlyList<PlayerCard> cards) =>
        new(0, [.. cards.Select(UserProfileStructViewModel.From)]);
}
