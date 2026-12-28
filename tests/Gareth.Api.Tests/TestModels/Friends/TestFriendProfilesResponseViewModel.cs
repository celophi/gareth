using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Friends;

public sealed record TestFriendProfilesResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestUserProfileViewModel> UserProfiles { get; init; }
}
