namespace Gareth.Api.Tests.TestModels.Missions;

public sealed record TestMissionReceiveRequestViewModel
{
    public IReadOnlyList<long> MasterMissionIds { get; set; } = [];

    public string? Hdr { get; set; }
}
