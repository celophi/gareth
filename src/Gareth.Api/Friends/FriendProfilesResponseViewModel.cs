namespace Gareth.Api.Friends;

public sealed record FriendProfilesResponseViewModel(int Code, IReadOnlyList<object> UserProfiles);
