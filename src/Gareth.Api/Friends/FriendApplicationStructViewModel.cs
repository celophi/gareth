using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Friends;

namespace Gareth.Api.Friends;

public sealed record FriendApplicationStructViewModel(string ApplicationId, UserProfileStructViewModel UserProfile)
{
    public static FriendApplicationStructViewModel From(FriendApplication application) =>
        new(application.Id, UserProfileStructViewModel.From(application.Player));
}
