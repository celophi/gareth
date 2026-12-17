namespace Gareth.Shared;

public sealed record ServerStatus(
    string Version,
    int AccountCount,
    string SigningKeyFingerprint,
    string ServerHash,
    string? CatalogHash,
    bool MaintenanceEnabled);
