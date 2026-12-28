using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Friends;

public sealed record TestFriendSearchResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserProfileViewModel UserProfile { get; init; }
}
