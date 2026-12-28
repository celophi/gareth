using Gareth.Shared.MasterData;
using System.Text;
using Gareth.Tools.Android;
using Gareth.Tools.MasterData;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;
using Gareth.Tools.Unity;

namespace Gareth.Tools.Preparing;

public sealed class ServerDataBuilder(IFileSystemProvider files, string outputDirectory)
{
    public const string AssetPackFolder = "assetpacks";
    public const string MasterDataFolder = "master";
    public const string CdnFolder = "cdn";
    public const string LayoutsFile = MasterTableLayouts.LayoutsFile;
    private const string AssetPackPrefix = "assets/assetpack/";
    private const string CdnPlatformFolder = "Android";

    public int ExtractAssetPacks(ZipReader apk, CancellationToken cancellationToken)
    {
        var packs = AssetPacksOf(apk);
        foreach (var pack in packs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var data = apk.Read(pack.Value);
            Write(Path.Combine(AssetPackFolder, pack.Key), stream => stream.Write(data));
        }

        return packs.Count;
    }

    public IReadOnlyDictionary<string, int> ExtractMasterData(ZipReader apk, ServerDataSource source, CancellationToken cancellationToken)
    {
        var password = ReadPassword(apk.Read(apk.Entry(ClientPatches.MetadataEntry)), source);
        var masterData = AssetBundle.Read(apk.Read(apk.Entry(source.MasterBundleEntry)));
        var gameText = ReadGameText(source);
        var rowCounts = new Dictionary<string, int>();
        foreach (var layout in source.MasterTables)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bundle = layout.IsGameText ? gameText : masterData;
            if (layout.IsGameText && bundle?.Contains(layout.AssetPath) != true)
            {
                Write(RelativePathOf(layout), stream => stream.Write("[]"u8));
                rowCounts[layout.Name] = 0;
                continue;
            }

            var table = new MasterTable(MasterDataCipher.Decrypt(bundle!.ReadTextAsset(layout.AssetPath), password));
            Write(RelativePathOf(layout), stream => rowCounts[layout.Name] = table.WriteJson(layout, stream));
        }

        Write(Path.Combine(MasterDataFolder, LayoutsFile), stream => stream.Write(Encoding.UTF8.GetBytes(LayoutsOf(source))));

        return rowCounts;
    }

    public void CopyCdn(IReadOnlyList<CdnFile> plan, CancellationToken cancellationToken)
    {
        foreach (var file in plan)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relativePath = Path.Combine(CdnFolder, CdnPlatformFolder, file.DownloadPath);
            var destination = Path.Combine(outputDirectory, relativePath);
            if (files.FileExists(destination) && files.SizeOf(destination) == file.Source.Length)
            {
                continue;
            }

            Write(relativePath, stream =>
            {
                using var contents = file.Source.Open();
                contents.CopyTo(stream);
            });
        }
    }

    public static IReadOnlyDictionary<string, ZipEntryRecord> AssetPacksOf(ZipReader apk) =>
        apk.Entries
            .Where(entry => entry.Name.StartsWith(AssetPackPrefix, StringComparison.Ordinal))
            .ToDictionary(entry => entry.Name[AssetPackPrefix.Length..]);

    public static string PathOf(string dataFolder, MasterTableLayout table) => Path.Combine(dataFolder, RelativePathOf(table));

    public static async Task<bool> HasMasterDataAsync(
        IFileSystemProvider files, string dataFolder, ServerDataSource source, CancellationToken cancellationToken)
    {
        var layouts = Path.Combine(dataFolder, MasterDataFolder, LayoutsFile);

        return source.MasterTables.All(table => files.FileExists(PathOf(dataFolder, table)))
            && files.FileExists(layouts)
            && await files.ReadAllTextAsync(layouts, cancellationToken) == LayoutsOf(source);
    }

    public static string LayoutsOf(ServerDataSource source) => MasterTableLayouts.TextOf(source.MasterTables);

    private static string RelativePathOf(MasterTableLayout table) => Path.Combine(MasterDataFolder, $"{table.Name}.json");

    private AssetBundle? ReadGameText(ServerDataSource source)
    {
        var folder = Path.Combine(outputDirectory, CdnFolder, CdnPlatformFolder, source.GameTextFolder);
        if (source.GameTextFolder.Length == 0 || !files.DirectoryExists(folder) || files.FilesIn(folder) is not [var path, ..])
        {
            return null;
        }

        using var contents = new MemoryStream();
        using (var stream = files.OpenRead(path))
        {
            stream.CopyTo(contents);
        }

        return AssetBundle.Read(contents.ToArray());
    }

    private static byte[] ReadPassword(byte[] metadata, ServerDataSource source) =>
        metadata.Length >= source.MasterPasswordOffset + ServerDataSource.MasterPasswordLength
            ? metadata[source.MasterPasswordOffset..(source.MasterPasswordOffset + ServerDataSource.MasterPasswordLength)]
            : throw new InvalidDataException("global-metadata.dat is too short to hold the master data password.");

    private void Write(string relativePath, Action<Stream> write)
    {
        var destination = Path.Combine(outputDirectory, relativePath);
        var partial = destination + ".partial";
        try
        {
            using var stream = files.Create(partial);
            write(stream);
        }
        catch
        {
            files.Delete(partial);
            throw;
        }

        files.Move(partial, destination);
    }
}
