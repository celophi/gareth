using System.CommandLine;
using Gareth.Tools.Originals;
using Gareth.Tools.Phones;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class BackupCommand
{
    public const string ApkName = "echoes-of-mana.apk";
    public const string DeviceDataName = "device-data.zip";

    public static Command Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        IProcessProvider processes)
    {
        var outputOption = new Option<string>("--output")
        {
            Description = "The folder to save the backup in. It must be empty or new.",
            DefaultValueFactory = _ => VerifyCommand.DefaultDirectory,
        };
        var deviceOption = PhoneOptions.CreateDevice();
        var adbOption = PhoneOptions.CreateAdb();

        var command = new Command("backup", "Copy the game and its downloaded data from the phone connected to this computer, and check the copy. It changes nothing on the phone.")
        {
            outputOption,
            deviceOption,
            adbOption,
        };

        command.SetAction((parseResult, cancellationToken) => new BackupRun(
                files, knownApks, sources, processes, parseResult.InvocationConfiguration.Output, parseResult.GetRequiredValue(adbOption))
            .RunAsync(parseResult.GetRequiredValue(outputOption), parseResult.GetValue(deviceOption), cancellationToken));

        return command;
    }

    private sealed class BackupRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        IProcessProvider processes,
        TextWriter output,
        string adb)
    {
        private const string BaseApk = "base.apk";
        private const string PartialSuffix = ".partial";

        private readonly List<string> _created = [];

        public async Task<int> RunAsync(string directory, string? device, CancellationToken cancellationToken)
        {
            var isCopying = false;
            var isSaved = false;
            var run = new OperatorRun(output)
            {
                DescribeMissing = PhoneFinder.DescribeMissing,
                IsExpected = exception => exception is OperationCanceledException or IOException or InvalidDataException or UnauthorizedAccessException,
                WriteFailureAsync = async exception =>
                {
                    await output.WriteLineAsync(exception.Message);
                    if (isCopying)
                    {
                        await output.WriteLineAsync("The game was NOT backed up. It is still on the phone, unchanged: don't uninstall it.");
                    }
                },
            };

            try
            {
                var exitCode = await run.RunAsync(async () =>
                {
                    if (files.DirectoryExists(directory) && files.FilesIn(directory) is [var existing, ..])
                    {
                        await output.WriteLineAsync(
                            $"{Path.GetFullPath(directory)} already has files, such as {Path.GetFileName(existing)}. Nothing was copied, to keep them safe. Choose another folder with --output.");
                        return ExitCodes.Failed;
                    }

                    var serial = await new PhoneFinder(processes, adb).FindAsync(device, cancellationToken);
                    isCopying = true;
                    await CopyAsync(new InstalledGame(files, processes, output, adb, serial), serial, directory, cancellationToken);
                    isSaved = true;
                    return ExitCodes.Succeeded;
                });

                return exitCode == ExitCodes.Succeeded ? await CheckAsync(directory, cancellationToken) : exitCode;
            }
            finally
            {
                if (!isSaved)
                {
                    _created.Where(files.FileExists).ToList().ForEach(files.Delete);
                }
            }
        }

        private static string NameOf(string apkPath)
        {
            var name = apkPath[(apkPath.LastIndexOf('/') + 1)..];
            return name == BaseApk ? ApkName : $"{Path.GetFileNameWithoutExtension(ApkName)}-{name}";
        }

        private async Task CopyAsync(InstalledGame game, string serial, string directory, CancellationToken cancellationToken)
        {
            var apks = await game.FindApksAsync(cancellationToken);
            var dataFiles = await game.CountDataFilesAsync(cancellationToken);

            foreach (var apk in apks)
            {
                await output.WriteLineAsync($"Copying {NameOf(apk)} from {serial}");
                await SaveAsync(Path.Combine(directory, NameOf(apk)), partial => game.CopyApkAsync(apk, partial, cancellationToken));
            }

            await output.WriteLineAsync("Copying the game's data, about 6 GB. This takes 10 minutes or more. Keep the phone plugged in.");
            await SaveAsync(Path.Combine(directory, DeviceDataName), partial => game.CopyDataAsync(partial, dataFiles, cancellationToken));
        }

        private async Task SaveAsync(string path, Func<string, Task> copyAsync)
        {
            var partial = path + PartialSuffix;
            _created.Add(partial);
            await copyAsync(partial);
            files.Move(partial, path);
            _created.Add(path);
        }

        private async Task<int> CheckAsync(string directory, CancellationToken cancellationToken)
        {
            var exitCode = await VerifyCommand.RunAsync(files, knownApks, sources, output, directory, cancellationToken);
            await output.WriteLineAsync();
            if (exitCode == ExitCodes.Succeeded)
            {
                await output.WriteLineAsync("The game is backed up. Copy both files to another drive or computer as well: they can't be downloaded again.");
            }
            else
            {
                await output.WriteLineAsync("WARNING: everything the phone has was copied, but it is not the complete original game. See the check above.");
                await output.WriteLineAsync("         If the phone has a copy that Gareth patched, its APK can't replace the original one.");
            }

            await output.WriteLineAsync("The game's private data is not in the backup: the original account's identity and settings. Only a rooted phone can copy it.");
            await output.WriteLineAsync("Don't root the phone to get it without a complete backup: rooting usually erases the phone, and the game with it.");
            return exitCode;
        }
    }
}
