namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestMissionViewModel
{
    public required long MasterMissionId { get; init; }

    public required int Progress { get; init; }

    public required int Status { get; init; }
}
