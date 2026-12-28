using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Friends;

public sealed record TestFriendApplicationViewModel
{
    public required string ApplicationId { get; init; }

    public required TestUserProfileViewModel UserProfile { get; init; }
}
