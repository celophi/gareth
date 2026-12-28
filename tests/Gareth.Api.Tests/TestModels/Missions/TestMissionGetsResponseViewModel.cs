using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Missions;

public sealed record TestMissionGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestMissionViewModel> Missions { get; init; }
}
