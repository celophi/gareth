using Gareth.Shared.MasterData;
using System.Text;
using Gareth.Tools.Catalogs;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;

namespace Gareth.Tools.Tests.Common;

public static class SyntheticOriginals
{
    public const string OtherBundleEntry = "assets/assetpack/bbbb/other.bundle";
    public const string CachedBundleEntry = $"{CacheFolder}/cached-one.bundle/cccc/__data";
    public const string CatalogEntry = $"{CacheFolder}/dddd_en_eeee.bundle/dddd/__data";
    public const int PasswordOffset = 10;
    private const string MasterBundleEntry = "assets/assetpack/aaaa/master.bundle";
    private const string CacheFolder = "sdcard/files/UnityCache/Shared";

    private static readonly MasterTableLayout Layout = new("MasterThing", [new("Label", MasterColumnType.Text, 0), new("Id", MasterColumnType.LongNumber, 1)]);

    public static Dictionary<string, ServerDataSource> Sources { get; } = new()
    {
        [SyntheticApk.Version] = new ServerDataSource(MasterBundleEntry, PasswordOffset, [Layout], "dddd", "eeee"),
    };

    public static byte[] Table() => SyntheticMasterTable.Create(
        2,
        new Dictionary<int, object> { [1] = 1L, [0] = "one" },
        new Dictionary<int, object> { [1] = 2L, [0] = "two" });

    public static Dictionary<string, byte[]> ApkEntries() => ApkEntries(Table());

    public static Dictionary<string, byte[]> ApkEntries(byte[] table)
    {
        var password = Enumerable.Range(0, ServerDataSource.MasterPasswordLength).Select(value => (byte)(value * 3)).ToArray();
        return new Dictionary<string, byte[]>
        {
            [ClientPatches.MetadataEntry] = [.. new byte[PasswordOffset], .. password, 1, 2, 3],
            [MasterBundleEntry] = SyntheticBundle.Create(new Dictionary<string, byte[]> { [Layout.AssetPath] = SyntheticMasterTable.Encrypt(table, password) }),
            [OtherBundleEntry] = Encoding.UTF8.GetBytes("another bundle"),
            ["assets/bin/Data/other.bytes"] = Encoding.UTF8.GetBytes("not an asset pack"),
        };
    }

    public static Dictionary<string, byte[]> DeviceDataEntries() => DeviceDataEntries(CatalogEntry, "dddd");

    public static Dictionary<string, byte[]> OtherLanguageDeviceDataEntries() =>
        DeviceDataEntries($"{CacheFolder}/ffff_fr_abab.bundle/ffff/__data", "ffff");

    private static Dictionary<string, byte[]> DeviceDataEntries(string catalogEntry, string catalogHash)
    {
        var catalog = SyntheticCatalog.Create(("bbbb", "other.bundle", "cached-other.bundle"), ("cccc", "one.bundle", "cached-one.bundle"));
        return new Dictionary<string, byte[]>
        {
            [catalogEntry] = SyntheticBundle.Create(new Dictionary<string, byte[]>
            {
                ["catalog.bytes"] = SyntheticMasterTable.Encrypt(catalog, AssetCatalog.PasswordFor(catalogHash)),
            }),
            [CachedBundleEntry] = SyntheticBundle.Create(new Dictionary<string, byte[]> { ["one.bytes"] = Encoding.UTF8.GetBytes("a cached bundle") }),
            [$"{CacheFolder}/cached-one.bundle/cccc/__info"] = Encoding.UTF8.GetBytes("cache information"),
            ["data/private.txt"] = Encoding.UTF8.GetBytes("the device's own data"),
        };
    }
}
