using System.CommandLine;
using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Originals;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class VerifyCommand
{
    public const string DefaultDirectory = ServerFolder.OriginalsDirectory;

    public static Command Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources)
    {
        var directoryOption = new Option<string>("--originals")
        {
            Description = "The folder with your APK and device data backup.",
            DefaultValueFactory = _ => DefaultDirectory,
        };

        var command = new Command("verify", "Check that your APK and device data backup are the ones Gareth is built for, and complete.")
        {
            directoryOption,
        };

        command.SetAction((parseResult, cancellationToken) => RunAsync(
            files, knownApks, sources, parseResult.InvocationConfiguration.Output, parseResult.GetRequiredValue(directoryOption), cancellationToken));

        return command;
    }

    public static Task<int> RunAsync(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        TextWriter output,
        string directory,
        CancellationToken cancellationToken) =>
        new VerifyRun(files, knownApks, sources, output).RunAsync(directory, cancellationToken);

    private sealed class VerifyRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        TextWriter output)
    {
        private readonly Dictionary<string, string> _apks = [];
        private readonly SortedSet<string> _completeVersions = new(StringComparer.Ordinal);
        private string? _unsupportedApk;
        private bool _canBeTried;

        public async Task<int> RunAsync(string directory, CancellationToken cancellationToken)
        {
            if (!files.DirectoryExists(directory))
            {
                await output.WriteLineAsync($"There is no folder {Path.GetFullPath(directory)}. Put your APK and device data backup there.");
                return ExitCodes.Failed;
            }

            await output.WriteLineAsync($"Checking the files in {Path.GetFullPath(directory)}");
            foreach (var path in await FindApksAsync(directory, cancellationToken))
            {
                await output.WriteLineAsync(await DescribeAsync(path));
            }

            return await WriteResultAsync();
        }

        private async Task<IReadOnlyList<string>> FindApksAsync(string directory, CancellationToken cancellationToken)
        {
            var finder = new ApkFinder(files, knownApks);
            var others = new List<string>();
            foreach (var path in files.FilesIn(directory))
            {
                if (await finder.IdentifyAsync(path, cancellationToken) is { } known)
                {
                    _apks[known.Version] = path;
                    var usualName = known.StandardFileName == Path.GetFileName(path) ? string.Empty : $", usually named {known.StandardFileName}";
                    await output.WriteLineAsync($"  APK          {Path.GetFileName(path)}: {known.Version}{usualName}");
                }
                else if (ApkFinder.IsNamedLikeAnApk(path))
                {
                    _unsupportedApk ??= path;
                    await output.WriteLineAsync($"  APK          {Path.GetFileName(path)}: not the one Gareth is built for");
                }
                else
                {
                    others.Add(path);
                }
            }

            return others;
        }

        private async Task<string> DescribeAsync(string path)
        {
            foreach (var (version, source) in sources)
            {
                using var backup = DeviceDataBackup.TryOpen(files, path, source);
                if (backup is not null)
                {
                    var origin = backup.IsExpected ? version : "not the data Gareth is built for";
                    return $"  device data  {Path.GetFileName(path)}: {origin}, {await CheckAsync(backup, version)}";
                }
            }

            return $"  unknown      {Path.GetFileName(path)}";
        }

        private async Task<string> CheckAsync(DeviceDataBackup backup, string version)
        {
            var isSupported = _apks.TryGetValue(version, out var apkPath);
            apkPath ??= _unsupportedApk;
            if (apkPath is null)
            {
                return "not checked without an APK";
            }

            try
            {
                await using var apk = files.OpenRead(apkPath);
                var check = backup.Check(new ZipReader(apk));
                _canBeTried |= check.Files.Count > 0;
                if (isSupported && backup.IsExpected && check.IsComplete)
                {
                    _completeVersions.Add(version);
                }

                return check.Describe();
            }
            catch (Exception exception) when (exception is InvalidDataException or CryptographicException or IOException)
            {
                return $"damaged: {exception.Message}";
            }
        }

        private async Task<int> WriteResultAsync()
        {
            if (_completeVersions.Count > 0)
            {
                await output.WriteLineAsync($"Found the APK and a complete device data backup for {string.Join(", ", _completeVersions)}.");
                return ExitCodes.Succeeded;
            }

            if (_canBeTried)
            {
                await output.WriteLineAsync("WARNING: these are not the APK and the complete backup Gareth is built for.");
                await output.WriteLineAsync("         You can still try prepare and patch with them. It is not supported: they may fail, or the game may not work.");
            }

            await output.WriteLineAsync("Gareth is built for this APK and a complete device data backup of the same version:");
            foreach (var known in knownApks)
            {
                await output.WriteLineAsync($"  APK {known.Version}: {known.StandardFileName}");
                await output.WriteLineAsync($"    SHA-256 {known.Sha256}");
                if (sources.TryGetValue(known.Version, out var source))
                {
                    await output.WriteLineAsync($"  Device data backup for {known.Version}");
                    await output.WriteLineAsync($"    {DeviceDataBackup.Describe(source)}");
                }
            }

            return ExitCodes.Failed;
        }
    }
}
