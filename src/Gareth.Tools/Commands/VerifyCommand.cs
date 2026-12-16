using System.CommandLine;
using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Originals;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class VerifyCommand
{
    public const string DefaultDirectory = "data/originals";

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

        var command = new Command("verify", "Check that Gareth supports your APK and that your device data backup is complete.")
        {
            directoryOption,
        };

        command.SetAction((parseResult, cancellationToken) => new VerifyRun(files, knownApks, sources, parseResult.InvocationConfiguration.Output)
            .RunAsync(parseResult.GetRequiredValue(directoryOption), cancellationToken));

        return command;
    }

    private sealed class VerifyRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        TextWriter output)
    {
        private readonly Dictionary<string, string> _apks = [];
        private readonly SortedSet<string> _completeVersions = new(StringComparer.Ordinal);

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
                    return $"  device data  {Path.GetFileName(path)}: {version}, {await CheckAsync(backup, version)}";
                }
            }

            return $"  unknown      {Path.GetFileName(path)}";
        }

        private async Task<string> CheckAsync(DeviceDataBackup backup, string version)
        {
            if (!_apks.TryGetValue(version, out var apkPath))
            {
                return "not checked without its APK";
            }

            try
            {
                await using var apk = files.OpenRead(apkPath);
                var check = backup.Check(new ZipReader(apk));
                if (check.IsComplete)
                {
                    _completeVersions.Add(version);
                }

                return check.Describe();
            }
            catch (Exception exception) when (exception is InvalidDataException or CryptographicException)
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

            await output.WriteLineAsync("Not found: a supported APK and a complete device data backup of the same version.");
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
