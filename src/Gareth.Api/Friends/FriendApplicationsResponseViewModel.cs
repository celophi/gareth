namespace Gareth.Api.Friends;

public sealed record FriendApplicationsResponseViewModel(int Code, IReadOnlyList<object> Applications);
