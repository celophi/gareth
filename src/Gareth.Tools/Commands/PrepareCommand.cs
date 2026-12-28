using System.CommandLine;
using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Originals;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class PrepareCommand
{
    public const string DefaultOutputDirectory = ServerFolder.ServerDataDirectory;
    public const string CatalogHashFile = "catalog-hash.txt";

    public static Command Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources)
    {
        var apkOption = new Option<string?>("--apk")
        {
            Description = "The original APK. By default, the one in --originals.",
        };
        var deviceDataOption = new Option<string?>("--device-data")
        {
            Description = "A zip of the game's UnityCache folder from a device. By default, the one in --originals.",
        };
        var originalsOption = new Option<string>("--originals")
        {
            Description = "The folder to look for the original APK and device data backup in.",
            DefaultValueFactory = _ => VerifyCommand.DefaultDirectory,
        };
        var outputOption = new Option<string>("--output")
        {
            Description = "The server's data folder. It needs about 7 GB.",
            DefaultValueFactory = _ => DefaultOutputDirectory,
        };

        var command = new Command("prepare", "Build the server's asset packs, master data and CDN from your originals.")
        {
            apkOption,
            deviceDataOption,
            originalsOption,
            outputOption,
        };

        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            var folder = parseResult.GetRequiredValue(outputOption);
            var exitCode = await RunAsync(
                files,
                knownApks,
                sources,
                output,
                parseResult.GetValue(apkOption),
                parseResult.GetValue(deviceDataOption),
                parseResult.GetRequiredValue(originalsOption),
                folder,
                cancellationToken);
            if (exitCode == ExitCodes.Succeeded)
            {
                var catalogHash = (await files.ReadAllTextAsync(Path.Combine(folder, CatalogHashFile), cancellationToken)).Trim();
                await output.WriteLineAsync($"The server's Game:CatalogHash setting must be {catalogHash}.");
                await output.WriteLineAsync($"With Docker, put GARETH_CATALOG_HASH={catalogHash} in .env. The start command does that for you.");
            }

            return exitCode;
        });

        return command;
    }

    internal static Task<int> RunAsync(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        TextWriter output,
        string? apk,
        string? deviceData,
        string originals,
        string outputDirectory,
        CancellationToken cancellationToken) =>
        new PrepareRun(files, knownApks, sources, output).RunAsync(apk, deviceData, originals, outputDirectory, cancellationToken);

    internal static Task<int> UpdateMasterDataAsync(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        TextWriter output,
        string? apk,
        string originals,
        string outputDirectory,
        CancellationToken cancellationToken) =>
        new PrepareRun(files, knownApks, sources, output).UpdateMasterDataAsync(apk, originals, outputDirectory, cancellationToken);

    private sealed class PrepareRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        TextWriter output)
    {
        private readonly CompatibilityWarnings _warnings = new(output);

        public Task<int> RunAsync(string? apk, string? deviceData, string originals, string outputDirectory, CancellationToken cancellationToken) =>
            WithOriginalAsync(apk, originals, (original, source) => PrepareAsync(original, source, deviceData, originals, outputDirectory, cancellationToken), cancellationToken);

        public Task<int> UpdateMasterDataAsync(string? apk, string originals, string outputDirectory, CancellationToken cancellationToken) =>
            WithOriginalAsync(apk, originals, async (original, source) =>
            {
                await using var apkStream = files.OpenRead(original.Path);
                await BuildMasterDataAsync(new ZipReader(apkStream), source, new ServerDataBuilder(files, outputDirectory), cancellationToken);
                return ExitCodes.Succeeded;
            }, cancellationToken);

        private async Task<int> WithOriginalAsync(
            string? apk, string originals, Func<SelectedApk, ServerDataSource, Task<int>> runAsync, CancellationToken cancellationToken)
        {
            return await _warnings.Run(exception => exception is InvalidDataException or CryptographicException or IOException).RunAsync(async () =>
            {
                await output.WriteLineAsync("Checking the originals");
                var original = await new ApkFinder(files, knownApks).FindAsync(apk, originals, cancellationToken);
                await _warnings.CheckAsync(original);
                var version = original.Target.Version;
                if (!sources.TryGetValue(version, out var source))
                {
                    await output.WriteLineAsync($"Preparing version {version} is not supported.");
                    return ExitCodes.Failed;
                }

                return await runAsync(original, source);
            });
        }

        private async Task<int> PrepareAsync(
            SelectedApk original, ServerDataSource source, string? deviceData, string originals, string outputDirectory, CancellationToken cancellationToken)
        {
            var version = original.Target.Version;
            using var backup = DeviceDataBackup.Find(files, deviceData, originals, source);
            await _warnings.CheckAsync(backup, version);
            await using var apkStream = files.OpenRead(original.Path);
            var apkReader = new ZipReader(apkStream);
            var check = backup.Check(apkReader);
            if (check.Files.Count == 0)
            {
                await output.WriteLineAsync("The device data backup has nothing to use: its list of the game's files is damaged.");
                return ExitCodes.Failed;
            }

            await _warnings.CheckAsync(check);
            await output.WriteLineAsync($"Preparing {Path.GetFullPath(outputDirectory)} for {version}");
            await BuildAsync(apkReader, check.Files, backup.Source, new ServerDataBuilder(files, outputDirectory), cancellationToken);
            await files.WriteAllTextAsync(Path.Combine(outputDirectory, CatalogHashFile), backup.Source.CatalogHash + "\n", cancellationToken);
            return ExitCodes.Succeeded;
        }

        private async Task BuildAsync(
            ZipReader apk, IReadOnlyList<CdnFile> cdn, ServerDataSource source, ServerDataBuilder builder, CancellationToken cancellationToken)
        {
            var packs = builder.ExtractAssetPacks(apk, cancellationToken);
            await output.WriteLineAsync($"  {ServerDataBuilder.AssetPackFolder,-10}  {packs} bundles");

            await output.WriteLineAsync($"  {ServerDataBuilder.CdnFolder,-10}  copying {cdn.Count} files, {cdn.Sum(file => file.Source.Length) / 1e9:0.0} GB");
            builder.CopyCdn(cdn, cancellationToken);
            await BuildMasterDataAsync(apk, source, builder, cancellationToken);
            await output.WriteLineAsync(_warnings.Any ? "Done. Remember the warnings above if something does not work." : "Done.");
        }

        private async Task BuildMasterDataAsync(ZipReader apk, ServerDataSource source, ServerDataBuilder builder, CancellationToken cancellationToken)
        {
            var rowCounts = builder.ExtractMasterData(apk, source, cancellationToken);
            foreach (var (table, rows) in rowCounts)
            {
                await output.WriteLineAsync($"  {ServerDataBuilder.MasterDataFolder,-10}  {table}: {rows} rows");
            }

            if (source.MasterTables.Any(table => table.IsGameText && rowCounts[table.Name] == 0))
            {
                await output.WriteLineAsync("  The game's English names were not found in the device data, so the dashboard shows ids instead of some names. The game is not affected.");
            }
        }
    }
}
