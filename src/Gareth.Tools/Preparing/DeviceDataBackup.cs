using System.IO.Compression;
using System.Text.RegularExpressions;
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

    private static readonly Regex AnyCatalog = new(
        $@"(?:^|/)({CacheFolder}/([0-9a-f]+)_([A-Za-z-]+)_([0-9a-f]+)\.bundle/\2/{CachedFileName})$",
        RegexOptions.Compiled);

    private readonly ZipArchive _archive;
    private readonly Dictionary<string, ZipArchiveEntry> _entries;
    private readonly string _root;

    private DeviceDataBackup(ZipArchive archive, ServerDataSource source, Dictionary<string, ZipArchiveEntry> entries, string root, bool isExpected)
    {
        _archive = archive;
        Source = source;
        _entries = entries;
        _root = root;
        IsExpected = isExpected;
    }

    public ServerDataSource Source { get; }

    public bool IsExpected { get; }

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

        if (RootOf(entries, source) is { } root)
        {
            return new DeviceDataBackup(archive, source, entries, root, isExpected: true);
        }

        if (AnyCatalogIn(entries, source) is { } other)
        {
            return new DeviceDataBackup(archive, other, entries, RootOf(entries, other)!, isExpected: false);
        }

        archive.Dispose();
        return null;
    }

    public static DeviceDataBackup Find(IFileSystemProvider files, string? path, string originals, ServerDataSource source)
    {
        if (path is null)
        {
            return FindIn(files, originals, source)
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
        var catalog = _entries[_root + CachedPath(Source.CatalogCacheName, Source.CatalogHash)];
        if (!IsWhole(catalog))
        {
            return new DeviceDataCheck([], [], [Source.CatalogDownloadPath]);
        }

        var packs = ServerDataBuilder.AssetPacksOf(apk);
        var whole = new List<CdnFile> { new(catalog, Source.CatalogDownloadPath) };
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

    private static DeviceDataBackup? FindIn(IFileSystemProvider files, string originals, ServerDataSource source)
    {
        DeviceDataBackup? unexpected = null;
        foreach (var file in files.DirectoryExists(originals) ? files.FilesIn(originals) : [])
        {
            var backup = TryOpen(files, file, source);
            if (backup is { IsExpected: true })
            {
                unexpected?.Dispose();
                return backup;
            }

            if (unexpected is null)
            {
                unexpected = backup;
            }
            else
            {
                backup?.Dispose();
            }
        }

        return unexpected;
    }

    private static string? RootOf(Dictionary<string, ZipArchiveEntry> entries, ServerDataSource source)
    {
        var catalogPath = CachedPath(source.CatalogCacheName, source.CatalogHash);
        return entries.Keys.FirstOrDefault(name => $"/{name}".EndsWith($"/{catalogPath}", StringComparison.Ordinal))?[..^catalogPath.Length];
    }

    private static ServerDataSource? AnyCatalogIn(Dictionary<string, ZipArchiveEntry> entries, ServerDataSource source) =>
        entries
            .OrderByDescending(entry => entry.Value.LastWriteTime)
            .Select(entry => AnyCatalog.Match(entry.Key))
            .Where(match => match.Success)
            .Select(match => source with
            {
                CatalogHash = match.Groups[2].Value,
                CatalogLanguage = match.Groups[3].Value,
                CatalogVersion = match.Groups[4].Value,
            })
            .FirstOrDefault();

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
        return AssetCatalog.ReadBundles(MasterDataCipher.Decrypt(encrypted, AssetCatalog.PasswordFor(Source.CatalogHash)));
    }
}
