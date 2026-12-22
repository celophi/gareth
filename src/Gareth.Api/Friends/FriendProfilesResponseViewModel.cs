using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Friends;

public sealed record FriendProfilesResponseViewModel(int Code, IReadOnlyList<UserProfileStructViewModel> UserProfiles);
