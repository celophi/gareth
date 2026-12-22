using Gareth.Domain.Players;

namespace Gareth.Application.Friends;

public sealed record FriendHelper(UserId UserId, UserStatus Status, FriendSupporter Supporter, int UsesToday);
