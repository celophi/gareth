using System.CommandLine;
using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Originals;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class PrepareCommand
{
    public const string DefaultOutputDirectory = "data/server";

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

        command.SetAction((parseResult, cancellationToken) => new PrepareRun(files, knownApks, sources, parseResult.InvocationConfiguration.Output)
            .RunAsync(
                parseResult.GetValue(apkOption),
                parseResult.GetValue(deviceDataOption),
                parseResult.GetRequiredValue(originalsOption),
                parseResult.GetRequiredValue(outputOption),
                cancellationToken));

        return command;
    }

    private sealed class PrepareRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        TextWriter output)
    {
        private readonly CompatibilityWarnings _warnings = new(output);

        public async Task<int> RunAsync(string? apk, string? deviceData, string originals, string outputDirectory, CancellationToken cancellationToken)
        {
            try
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
                return ExitCodes.Succeeded;
            }
            catch (Exception exception) when (exception is OriginalNotFoundException or InvalidDataException or CryptographicException or IOException
                || (_warnings.Any && exception is not OperationCanceledException))
            {
                await _warnings.WriteFailureAsync(exception);
                return ExitCodes.Failed;
            }
        }

        private async Task BuildAsync(
            ZipReader apk, IReadOnlyList<CdnFile> cdn, ServerDataSource source, ServerDataBuilder builder, CancellationToken cancellationToken)
        {
            var packs = builder.ExtractAssetPacks(apk, cancellationToken);
            await output.WriteLineAsync($"  {ServerDataBuilder.AssetPackFolder,-10}  {packs} bundles");

            foreach (var (table, rows) in builder.ExtractMasterData(apk, source, cancellationToken))
            {
                await output.WriteLineAsync($"  {ServerDataBuilder.MasterDataFolder,-10}  {table}: {rows} rows");
            }

            await output.WriteLineAsync($"  {ServerDataBuilder.CdnFolder,-10}  copying {cdn.Count} files, {cdn.Sum(file => file.Source.Length) / 1e9:0.0} GB");
            builder.CopyCdn(cdn, cancellationToken);
            await output.WriteLineAsync($"Done. The server's Game:CatalogHash setting must be {source.CatalogHash}.");
            if (_warnings.Any)
            {
                await output.WriteLineAsync($"With Docker, put GARETH_CATALOG_HASH={source.CatalogHash} in .env. Remember the warnings above if something does not work.");
            }
        }
    }
}
