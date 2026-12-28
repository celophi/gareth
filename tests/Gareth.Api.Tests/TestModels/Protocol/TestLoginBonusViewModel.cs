namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestLoginBonusViewModel
{
    public required long MasterLoginBonusId { get; init; }

    public required int LastReceivedLap { get; init; }

    public required int LastReceivedDay { get; init; }

    public required long LastReceivedAt { get; init; }
}
