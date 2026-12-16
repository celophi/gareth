using System.IO.Compression;
using Gareth.Tools.Android;
using Gareth.Tools.Catalogs;
using Gareth.Tools.MasterData;
using Gareth.Tools.Originals;
using Gareth.Tools.Providers;
using Gareth.Tools.Unity;

namespace Gareth.Tools.Preparing;

public sealed class DeviceDataBackup : IDisposable
{
    public const string CacheFolder = "UnityCache/Shared";
    private const string CachedFileName = "__data";
    private const string CatalogAsset = "catalog.bytes";

    private readonly ZipArchive _archive;
    private readonly ServerDataSource _source;
    private readonly Dictionary<string, ZipArchiveEntry> _entries;
    private readonly string _root;

    private DeviceDataBackup(ZipArchive archive, ServerDataSource source, Dictionary<string, ZipArchiveEntry> entries, string root)
    {
        _archive = archive;
        _source = source;
        _entries = entries;
        _root = root;
    }

    public static DeviceDataBackup? TryOpen(IFileSystemProvider files, string path, ServerDataSource source)
    {
        var archive = TryOpenZip(files.OpenRead(path));
        if (archive is null)
        {
            return null;
        }

        var entries = new Dictionary<string, ZipArchiveEntry>();
        foreach (var entry in archive.Entries)
        {
            entries[entry.FullName.Replace('\\', '/')] = entry;
        }

        var catalogPath = CachedPath(source.CatalogCacheName, source.CatalogHash);
        var catalog = entries.Keys.FirstOrDefault(name => $"/{name}".EndsWith($"/{catalogPath}", StringComparison.Ordinal));
        if (catalog is null)
        {
            archive.Dispose();
            return null;
        }

        return new DeviceDataBackup(archive, source, entries, catalog[..^catalogPath.Length]);
    }

    public static DeviceDataBackup Find(IFileSystemProvider files, string? path, string originals, ServerDataSource source)
    {
        if (path is null)
        {
            var candidates = files.DirectoryExists(originals) ? files.FilesIn(originals) : [];
            return candidates.Select(file => TryOpen(files, file, source)).FirstOrDefault(backup => backup is not null)
                ?? throw new OriginalNotFoundException($"There is no device data backup in {Path.GetFullPath(originals)}. {Describe(source)}");
        }

        if (!files.FileExists(path))
        {
            throw new OriginalNotFoundException($"There is no file {Path.GetFullPath(path)}.");
        }

        return TryOpen(files, path, source)
            ?? throw new OriginalNotFoundException($"{Path.GetFullPath(path)} is not a device data backup. {Describe(source)}");
    }

    public static string Describe(ServerDataSource source) =>
        $"It must be a zip of the game's {CacheFolder} folder from a device that has the game's last update in English, which has {source.CatalogCacheName} in that folder.";

    public DeviceDataCheck Check(ZipReader apk)
    {
        var catalog = _entries[_root + CachedPath(_source.CatalogCacheName, _source.CatalogHash)];
        if (!IsWhole(catalog))
        {
            return new DeviceDataCheck([], [], [_source.CatalogDownloadPath]);
        }

        var packs = ServerDataBuilder.AssetPacksOf(apk);
        var whole = new List<CdnFile> { new(catalog, _source.CatalogDownloadPath) };
        var missing = new List<string>();
        var damaged = new List<string>();
        foreach (var bundle in ReadCatalog(catalog).Where(bundle => !packs.ContainsKey(bundle.DownloadPath)))
        {
            if (!_entries.TryGetValue(_root + CachedPath(bundle.CacheName, bundle.Hash), out var entry))
            {
                missing.Add(bundle.DownloadPath);
            }
            else if (!IsWhole(entry))
            {
                damaged.Add(bundle.DownloadPath);
            }
            else
            {
                whole.Add(new CdnFile(entry, bundle.DownloadPath));
            }
        }

        return new DeviceDataCheck(whole, missing, damaged);
    }

    public void Dispose() => _archive.Dispose();

    private static ZipArchive? TryOpenZip(Stream stream)
    {
        try
        {
            return new ZipArchive(stream, ZipArchiveMode.Read);
        }
        catch (InvalidDataException)
        {
            stream.Dispose();
            return null;
        }
    }

    private static bool IsWhole(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        return UnityBundle.ReadLength(stream) == entry.Length;
    }

    private static string CachedPath(string cacheName, string hash) => $"{CacheFolder}/{cacheName}/{hash}/{CachedFileName}";

    private IReadOnlyList<CatalogBundle> ReadCatalog(ZipArchiveEntry entry)
    {
        using var contents = new MemoryStream();
        using (var stream = entry.Open())
        {
            stream.CopyTo(contents);
        }

        var encrypted = AssetBundle.Read(contents.ToArray()).ReadTextAsset(CatalogAsset);
        return AssetCatalog.ReadBundles(MasterDataCipher.Decrypt(encrypted, AssetCatalog.PasswordFor(_source.CatalogHash)));
    }
}
