using Gareth.Shared.MasterData;

namespace Gareth.Tools.Preparing;

public sealed record ServerDataSource(
    string MasterBundleEntry,
    int MasterPasswordOffset,
    IReadOnlyList<MasterTableLayout> MasterTables,
    string CatalogHash,
    string CatalogVersion,
    string CatalogLanguage = "en")
{
    public const int MasterPasswordLength = 64;

    public string GameTextFolder { get; init; } = string.Empty;

    public string CatalogCacheName => $"{CatalogHash}_{CatalogLanguage}_{CatalogVersion}.bundle";

    public string CatalogDownloadPath => $"{CatalogHash}/{CatalogVersion}.bundle";
}
