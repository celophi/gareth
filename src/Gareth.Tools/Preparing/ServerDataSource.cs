using Gareth.Tools.MasterData;

namespace Gareth.Tools.Preparing;

public sealed record ServerDataSource(
    string MasterBundleEntry,
    int MasterPasswordOffset,
    IReadOnlyList<MasterTableLayout> MasterTables,
    string CatalogHash,
    string CatalogVersion)
{
    public const int MasterPasswordLength = 64;

    public string CatalogCacheName => $"{CatalogHash}_en_{CatalogVersion}.bundle";

    public string CatalogDownloadPath => $"{CatalogHash}/{CatalogVersion}.bundle";
}
