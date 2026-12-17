using System.CommandLine;
using System.Globalization;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Phones;
using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class DeployCommand
{
    public static Command Create(IFileSystemProvider files, IProcessProvider processes)
    {
        var apkOption = new Option<string?>("--apk")
        {
            Description = $"The patched APK to install. By default, the one in {PatchCommand.DefaultOutputDirectory}.",
        };
        var deviceOption = PhoneOptions.CreateDevice();
        var adbOption = PhoneOptions.CreateAdb();
        var replaceOption = new Option<bool>("--replace")
        {
            Description = "Uninstall the game that is on the phone first. This deletes its assets and progress from the phone.",
        };
        var settingsOption = SettingsOption.Create();

        var command = new Command("deploy", "Install the patched game on the phone connected to this computer.")
        {
            apkOption,
            deviceOption,
            adbOption,
            replaceOption,
            settingsOption,
        };

        command.SetAction((parseResult, cancellationToken) => new DeployRun(
                files, processes, parseResult.InvocationConfiguration.Output, parseResult.GetRequiredValue(adbOption))
            .RunAsync(
                parseResult.GetValue(apkOption),
                parseResult.GetValue(deviceOption),
                parseResult.GetValue(replaceOption),
                parseResult.GetRequiredValue(settingsOption),
                cancellationToken));

        return command;
    }

    private sealed class DeployRun(IFileSystemProvider files, IProcessProvider processes, TextWriter output, string adb)
    {
        private static readonly string[] SignedWithAnotherKey = ["INSTALL_FAILED_UPDATE_INCOMPATIBLE", "INSTALL_FAILED_SHARED_USER_INCOMPATIBLE"];

        public async Task<int> RunAsync(string? apk, string? device, bool replace, string settingsPath, CancellationToken cancellationToken)
        {
            try
            {
                var settings = await ServerSettings.LoadAsync(files, settingsPath, cancellationToken);
                var folder = Path.GetDirectoryName(Path.GetFullPath(settingsPath))!;
                var apkPath = FindApk(apk, Path.GetFullPath(PatchCommand.DefaultOutputDirectory, folder));
                var serial = await new PhoneFinder(processes, adb).FindAsync(device, cancellationToken);

                if (!await InstallAsync(serial, apkPath, replace, cancellationToken))
                {
                    return ExitCodes.Failed;
                }

                await ConnectAsync(serial, settings, cancellationToken);
                return ExitCodes.Succeeded;
            }
            catch (Exception exception) when (exception is OriginalNotFoundException or PatchException)
            {
                await output.WriteLineAsync(exception.Message);
                return ExitCodes.Failed;
            }
            catch (ProgramNotFoundException exception)
            {
                await output.WriteLineAsync(PhoneFinder.DescribeMissing(exception));
                return ExitCodes.Failed;
            }
        }

        private string FindApk(string? apk, string folder)
        {
            if (apk is not null)
            {
                return files.FileExists(apk) ? apk : throw new OriginalNotFoundException($"There is no file {Path.GetFullPath(apk)}.");
            }

            var patched = files.DirectoryExists(folder)
                ? files.FilesIn(folder).Where(path => path.EndsWith(PatchCommand.PatchedSuffix, StringComparison.Ordinal)).ToList()
                : [];
            return patched switch
            {
                [var only] => only,
                [] => throw new OriginalNotFoundException($"There is no patched APK in {Path.GetFullPath(folder)}. Make one with patch."),
                _ => throw new OriginalNotFoundException($"There are several patched APKs in {Path.GetFullPath(folder)}. Choose one with --apk."),
            };
        }

        private async Task<bool> InstallAsync(string serial, string apkPath, bool replace, CancellationToken cancellationToken)
        {
            if (replace)
            {
                await output.WriteLineAsync($"Uninstalling the game that is on {serial}");
                await processes.RunAsync(adb, ["-s", serial, "uninstall", KnownApks.Package], null, cancellationToken);
            }

            await output.WriteLineAsync($"Installing {Path.GetFileName(apkPath)} on {serial}. This takes a minute or two.");
            var result = await processes.RunAsync(adb, ["-s", serial, "install", "-r", apkPath], null, cancellationToken);
            if (result.Succeeded)
            {
                return true;
            }

            if (SignedWithAnotherKey.Any(code => result.Output.Contains(code, StringComparison.Ordinal)))
            {
                await output.WriteLineAsync("The phone has a copy of the game from somewhere else, which must be uninstalled first.");
                await output.WriteLineAsync("WARNING: uninstalling it deletes the game's assets and progress from the phone. The assets cannot be downloaded again,");
                await output.WriteLineAsync("         so make a complete backup first, with the backup command. Then run deploy again with --replace.");
                return false;
            }

            await output.WriteLineAsync(result.Output.Trim());
            await output.WriteLineAsync("The phone did not accept the game. Its own message is above.");
            return false;
        }

        private async Task ConnectAsync(string serial, ServerSettings settings, CancellationToken cancellationToken)
        {
            if (settings[ServerSettings.Address] is not { } address)
            {
                await output.WriteLineAsync("Installed. Open the game on the phone.");
                return;
            }

            var server = ServerAddress.Parse(address);
            if (!server.IsThePhoneItself)
            {
                await output.WriteLineAsync($"Installed. Open the game on the phone, which must be able to reach {server.BaseUrl}.");
                return;
            }

            var phonePort = new Uri(server.BaseUrl).Port.ToString(CultureInfo.InvariantCulture);
            var result = await processes.RunAsync(
                adb, ["-s", serial, "reverse", $"tcp:{phonePort}", $"tcp:{settings[ServerSettings.Port] ?? phonePort}"], null, cancellationToken);
            await output.WriteLineAsync(result.Succeeded
                ? "Installed, and connected to the server over USB. Open the game on the phone. Run deploy again if you unplug it."
                : $"Installed, but the phone could not be connected to the server over USB: {result.Output.Trim()}");
        }
    }
}
