namespace Gareth.Shared;

public record ServerStatus(
    string Version,
    int AccountCount,
    string SigningKeyFingerprint,
    string ServerHash,
    string? CatalogHash,
    bool MaintenanceEnabled);
