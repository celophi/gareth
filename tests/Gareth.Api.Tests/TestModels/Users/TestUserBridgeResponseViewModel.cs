using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserBridgeResponseViewModel
{
    public required int Code { get; init; }

    public required string Token { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
