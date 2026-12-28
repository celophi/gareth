using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Friends;

public sealed record TestFriendMissionsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
