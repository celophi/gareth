namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestServerStatus
{
    public required string Version { get; init; }

    public required int AccountCount { get; init; }

    public required string SigningKeyFingerprint { get; init; }

    public required string ServerHash { get; init; }

    public required string? CatalogHash { get; init; }

    public required bool MaintenanceEnabled { get; init; }
}
