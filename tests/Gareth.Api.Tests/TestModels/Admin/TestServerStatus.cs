namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestServerStatus
{
    public string Version { get; init; } = default!;

    public int AccountCount { get; init; }

    public string SigningKeyFingerprint { get; init; } = default!;

    public string ServerHash { get; init; } = default!;

    public string? CatalogHash { get; init; }

    public bool MaintenanceEnabled { get; init; }
}
