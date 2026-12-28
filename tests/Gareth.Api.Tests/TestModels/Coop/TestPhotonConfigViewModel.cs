namespace Gareth.Api.Tests.TestModels.Coop;

public sealed record TestPhotonConfigViewModel
{
    public required string AppId { get; init; }

    public required string Server { get; init; }

    public required bool IsCloud { get; init; }

    public required bool IsServer { get; init; }
}
