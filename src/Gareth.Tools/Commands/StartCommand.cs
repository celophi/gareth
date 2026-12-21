using System.CommandLine;
using System.Globalization;
using System.Security.Cryptography;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class StartCommand
{
    private const int DefaultPort = 8900;
    private const int DefaultDashboardPort = 5107;
    private const int AdminKeyLength = 48;
    private const int MaxShiftWeeks = 5200;
    private const string Today = "today";

    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan AddressTimeout = TimeSpan.FromSeconds(5);

    public static Command Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        IProcessProvider processes,
        IWebProvider web,
        TimeProvider timeProvider)
    {
        var addressOption = new Option<string?>("--address")
        {
            Description = "The address phones reach this server at, such as http://203.0.113.7:8900. Remembered, so it is only needed once.",
        };
        var apkOption = new Option<string?>("--apk")
        {
            Description = "Your APK of the game. Remembered. By default, the one in data/originals.",
        };
        var deviceDataOption = new Option<string?>("--device-data")
        {
            Description = "Your zip of the game's UnityCache folder. By default, the one in data/originals.",
        };
        var portOption = new Option<int?>("--port")
        {
            Description = $"The port the server uses on this computer. By default, the one in an http:// address, or {DefaultPort}.",
        };
        var gameDateOption = new Option<string?>("--game-date")
        {
            Description = "The date the game shows, such as 2022-06-12, to play an event of that time again. Rounded to a whole number of weeks back, "
                + "so the weekday stays right. Remembered; give today to go back to the real date.",
        };
        var settingsOption = SettingsOption.Create();

        var command = new Command("start", "Build the server's data if it is not built yet, and start the server.")
        {
            addressOption,
            apkOption,
            deviceDataOption,
            portOption,
            gameDateOption,
            settingsOption,
        };

        command.SetAction((parseResult, cancellationToken) => new StartRun(
                files,
                knownApks,
                sources,
                processes,
                web,
                timeProvider,
                parseResult.InvocationConfiguration.Output,
                parseResult.GetRequiredValue(settingsOption))
            .RunAsync(
                parseResult.GetValue(addressOption),
                parseResult.GetValue(apkOption),
                parseResult.GetValue(deviceDataOption),
                parseResult.GetValue(portOption),
                parseResult.GetValue(gameDateOption),
                cancellationToken));

        return command;
    }

    private sealed class StartRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ServerDataSource> sources,
        IProcessProvider processes,
        IWebProvider web,
        TimeProvider timeProvider,
        TextWriter output,
        string settingsPath)
    {
        private readonly string _folder = Path.GetDirectoryName(Path.GetFullPath(settingsPath))!;

        public async Task<int> RunAsync(
            string? address, string? apk, string? deviceData, int? port, string? gameDate, CancellationToken cancellationToken)
        {
            try
            {
                var compose = Path.Combine(_folder, "compose.yaml");
                if (!files.FileExists(compose))
                {
                    await output.WriteLineAsync($"There is no compose.yaml in {_folder}. Run this in the folder that has it.");
                    return ExitCodes.Failed;
                }

                var settings = await ServerSettings.LoadAsync(files, settingsPath, cancellationToken);
                var server = ServerAddress.Parse(address ?? settings[ServerSettings.Address] ?? throw new PatchException(
                    "Say where phones will reach this server with --address: http://192.168.1.20:8900 for your own network, or http://203.0.113.7:8900 for the internet, with your own address."));
                var localPort = PortFor(server, port, address is null ? settings[ServerSettings.Port] : null);
                var shiftWeeks = gameDate is null ? RememberedWeeks(settings[ServerSettings.CalendarShiftWeeks]) : WeeksBackTo(gameDate);
                var dataFolder = Path.GetFullPath(settings[ServerSettings.Data] ?? Path.Combine("data", "server"), _folder);

                if (await BuildDataAsync(settings, dataFolder, apk, deviceData, cancellationToken) is not { } catalogHash)
                {
                    return ExitCodes.Failed;
                }

                settings[ServerSettings.Address] = server.BaseUrl;
                settings[ServerSettings.Port] = localPort.ToString(CultureInfo.InvariantCulture);
                settings[ServerSettings.CatalogHash] = catalogHash;
                settings[ServerSettings.AdminKey] ??= RandomNumberGenerator.GetHexString(AdminKeyLength, lowercase: true);
                if (gameDate is not null)
                {
                    settings[ServerSettings.CalendarShiftWeeks] = shiftWeeks == 0 ? null : shiftWeeks.ToString(CultureInfo.InvariantCulture);
                }
                await settings.SaveAsync(cancellationToken);

                return await StartAsync(compose, server, localPort, settings[ServerSettings.DashboardPort], shiftWeeks, cancellationToken);
            }
            catch (PatchException exception)
            {
                await output.WriteLineAsync(exception.Message);
                return ExitCodes.Failed;
            }
            catch (ProgramNotFoundException)
            {
                await output.WriteLineAsync("Docker was not found. Install it from https://docs.docker.com/get-started/get-docker/, start it, and try again.");
                return ExitCodes.Failed;
            }
        }

        private int WeeksBackTo(string gameDate)
        {
            if (string.Equals(gameDate, Today, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (!DateOnly.TryParseExact(gameDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                throw new PatchException($"--game-date must be a date such as 2022-06-12, or {Today}, not {gameDate}.");
            }

            var days = TodayDate().DayNumber - date.DayNumber;
            var weeks = (int)Math.Round(days / 7.0, MidpointRounding.AwayFromZero);
            return weeks is >= 0 and <= MaxShiftWeeks
                ? weeks
                : throw new PatchException($"--game-date must be a date from the last hundred years and not in the future, not {gameDate}.");
        }

        private static int RememberedWeeks(string? remembered) =>
            int.TryParse(remembered, NumberStyles.None, CultureInfo.InvariantCulture, out var weeks) ? weeks : 0;

        private DateOnly TodayDate() => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        private static int PortFor(ServerAddress server, int? requested, string? remembered)
        {
            var uri = new Uri(server.BaseUrl);
            return requested
                ?? (int.TryParse(remembered, NumberStyles.None, CultureInfo.InvariantCulture, out var port) ? port : (int?)null)
                ?? (uri.Scheme == Uri.UriSchemeHttp ? uri.Port : DefaultPort);
        }

        private async Task<string?> BuildDataAsync(
            ServerSettings settings, string dataFolder, string? apk, string? deviceData, CancellationToken cancellationToken)
        {
            var key = Path.GetFullPath(KeygenCommand.PathInDataFolder, dataFolder);
            if (!files.FileExists(key))
            {
                await KeygenCommand.RunAsync(files, key, force: false, TextWriter.Null, cancellationToken);
                await output.WriteLineAsync($"Made your server's key at {key}. Keep it private, and keep a copy: the games you patch trust only this key.");
            }

            var marker = Path.Combine(dataFolder, PrepareCommand.CatalogHashFile);
            if (apk is null && deviceData is null && files.FileExists(marker))
            {
                if (!await UpdateMasterDataAsync(settings, dataFolder, cancellationToken))
                {
                    return null;
                }

                await output.WriteLineAsync($"Using the data already built in {dataFolder}");
                return await ReadMarkerAsync(marker, cancellationToken);
            }

            if (apk is not null)
            {
                settings[ServerSettings.Apk] = Path.GetFullPath(apk);
            }

            var exitCode = await PrepareCommand.RunAsync(
                files,
                knownApks,
                sources,
                output,
                apk ?? settings[ServerSettings.Apk],
                deviceData,
                Path.GetFullPath(VerifyCommand.DefaultDirectory, _folder),
                dataFolder,
                cancellationToken);
            return exitCode == ExitCodes.Succeeded ? await ReadMarkerAsync(marker, cancellationToken) : null;
        }

        private async Task<bool> UpdateMasterDataAsync(ServerSettings settings, string dataFolder, CancellationToken cancellationToken)
        {
            foreach (var source in sources.Values)
            {
                if (await ServerDataBuilder.HasMasterDataAsync(files, dataFolder, source, cancellationToken))
                {
                    return true;
                }
            }

            await output.WriteLineAsync("This version of Gareth needs more of the game's data than was built before. Reading it from your APK.");
            var originals = Path.GetFullPath(VerifyCommand.DefaultDirectory, _folder);
            var exitCode = await PrepareCommand.UpdateMasterDataAsync(
                files,
                knownApks,
                sources,
                output,
                settings[ServerSettings.Apk] is { } apk && files.FileExists(apk) ? apk : null,
                originals,
                dataFolder,
                cancellationToken);
            if (exitCode != ExitCodes.Succeeded)
            {
                await output.WriteLineAsync($"Put your APK of the game in {originals} and start again. Your players and the rest of the data are not changed.");
            }

            return exitCode == ExitCodes.Succeeded;
        }

        private async Task<string> ReadMarkerAsync(string marker, CancellationToken cancellationToken) =>
            (await files.ReadAllTextAsync(marker, cancellationToken)).Trim();

        private async Task<int> StartAsync(
            string compose, ServerAddress server, int port, string? dashboardPort, int shiftWeeks, CancellationToken cancellationToken)
        {
            var isFromSource = files.FileExists(Path.Combine(_folder, "Dockerfile"));
            await output.WriteLineAsync(isFromSource
                ? "Building and starting the server. The first time takes a few minutes."
                : "Downloading and starting the server. The first time takes a few minutes.");
            string[] arguments = ["compose", "--project-directory", _folder, "--file", compose, "up", "--detach"];
            var result = await processes.RunAsync("docker", isFromSource ? [.. arguments, "--build"] : arguments, output, cancellationToken);
            if (!result.Succeeded)
            {
                await output.WriteLineAsync("Docker could not start the server. Its own message is above. Is Docker running?");
                return ExitCodes.Failed;
            }

            if (!await web.AnswersWithinAsync($"http://127.0.0.1:{port}/maintenance", StartTimeout, cancellationToken))
            {
                await output.WriteLineAsync("The server started but does not answer. Run docker compose logs server to see why.");
                return ExitCodes.Failed;
            }

            await WriteResultAsync(server, port, dashboardPort, shiftWeeks, cancellationToken);
            return ExitCodes.Succeeded;
        }

        private async Task WriteResultAsync(
            ServerAddress server, int port, string? dashboardPort, int shiftWeeks, CancellationToken cancellationToken)
        {
            await output.WriteLineAsync();
            await output.WriteLineAsync("The server is running.");
            await output.WriteLineAsync($"  For phones  {server.BaseUrl}");
            await output.WriteLineAsync($"  Dashboard   http://localhost:{dashboardPort ?? DefaultDashboardPort.ToString(CultureInfo.InvariantCulture)} (only on this computer)");
            if (shiftWeeks > 0)
            {
                var shown = TodayDate().AddDays(-7 * shiftWeeks);
                await output.WriteLineAsync(
                    $"  Game date   {shown.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} ({shiftWeeks} weeks back; start with --game-date {Today} to end it)");
            }

            if (!server.IsThePhoneItself && !await web.AnswersWithinAsync($"{server.BaseUrl}/maintenance", AddressTimeout, cancellationToken))
            {
                await output.WriteLineAsync();
                await output.WriteLineAsync($"WARNING: {server.BaseUrl} did not answer from this computer. Phones may not reach it either.");
                await output.WriteLineAsync($"         Allow port {port} through this computer's firewall and, for the internet, forward it on your router.");
                await output.WriteLineAsync("         Some routers only answer from outside: open that address with /maintenance at the end on a phone to be sure.");
            }

            await output.WriteLineAsync();
            await output.WriteLineAsync("Next, build the game for this address with patch, then put it on a connected phone with deploy.");
        }
    }
}
