using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Home;

public sealed record TestHomeTalkResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
