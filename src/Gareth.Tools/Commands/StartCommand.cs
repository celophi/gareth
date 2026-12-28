using System.CommandLine;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Gareth.Shared;
using Gareth.Tools.Database;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class StartCommand
{
    internal const int DefaultPort = 8900;
    internal const int DefaultDashboardPort = 5107;
    internal const int DefaultAdminPort = 8901;
    private const int AdminKeyLength = 48;
    private const string Replay = "replay";
    private const int MaxShiftWeeks = 5200;
    private const int DaysInWeek = 7;
    private const string MissingDocker =
        "Docker was not found. Install it from https://docs.docker.com/get-started/get-docker/, start it, and try again.";

    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan AddressTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan CertificateTimeout = TimeSpan.FromSeconds(60);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
            Description = "The address phones reach this server at, such as http://203.0.113.7:8900, or https://play.example.net for a domain. "
                + "With https://, Gareth's own proxy gets the domain a certificate: ports 80 and 443 must reach this computer. Remembered, so it is only needed once.",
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
            Description = $"The port the server uses on this computer. By default, the one in an http:// address, or else the last one, or {DefaultPort}.",
        };
        var gameDateOption = new Option<string?>("--game-date")
        {
            Description = "The date the game shows, such as 2022-06-12, to play an event of that time again. Rounded to a whole number of weeks back, "
                + "so the weekday stays right. The server keeps it; give today to go back to the real date, or replay to play the original year from launch, over and over. "
                + "A new server replays. The dashboard can change it too.",
        };
        var ownProxyOption = new Option<bool?>("--own-proxy")
        {
            Description = "Your own proxy or tunnel answers the address and passes requests to this computer's port, so Gareth runs none. "
                + "Remembered; --own-proxy false goes back to Gareth's.",
            Arity = ArgumentArity.ZeroOrOne,
        };
        var settingsOption = SettingsOption.Create();

        var command = new Command("start", "Build the server's data if it is not built yet, and start the server.")
        {
            addressOption,
            apkOption,
            deviceDataOption,
            portOption,
            gameDateOption,
            ownProxyOption,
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
                OwnProxy(parseResult, ownProxyOption),
                cancellationToken));

        return command;
    }

    private static bool? OwnProxy(ParseResult parseResult, Option<bool?> ownProxyOption) =>
        parseResult.GetResult(ownProxyOption) is { } given ? given.Tokens.Count == 0 || parseResult.GetValue(ownProxyOption) == true : null;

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
        private const int DatabasePasswordLength = 32;

        private readonly ServerFolder _server = ServerFolder.Of(settingsPath);
        private readonly string _folder = ServerFolder.Of(settingsPath).Root;

        public async Task<int> RunAsync(
            string? address, string? apk, string? deviceData, int? port, string? gameDate, bool? ownProxy, CancellationToken cancellationToken)
        {
            return await new OperatorRun(output) { DescribeMissing = _ => MissingDocker }.RunAsync(async () =>
            {
                var compose = _server.Compose;
                if (!files.FileExists(compose))
                {
                    await output.WriteLineAsync($"There is no compose.yaml in {_folder}. Run this in the folder that has it.");
                    return ExitCodes.Failed;
                }

                var settings = await ServerSettings.LoadAsync(files, settingsPath, cancellationToken);
                var server = ServerAddress.Parse(address ?? settings[ServerSettings.Address] ?? throw new OperatorException(
                    "Say where phones will reach this server with --address: http://192.168.1.20:8900 for your own network, or http://203.0.113.7:8900 for the internet, with your own address."));
                var localPort = PortFor(server, port, address is null || server.IsHttps ? settings[ServerSettings.Port] : null);
                var proxy = ServerProxy.For(server, ownProxy, settings);
                var wasBundled = ServerProxy.WasBundled(settings);
                CheckGameDate(gameDate);
                var dataFolder = _server.ServerData(settings);

                if (await BuildDataAsync(settings, dataFolder, apk, deviceData, cancellationToken) is not { } catalogHash)
                {
                    return ExitCodes.Failed;
                }

                settings[ServerSettings.Address] = server.BaseUrl;
                settings[ServerSettings.Port] = localPort.ToString(CultureInfo.InvariantCulture);
                settings[ServerSettings.CatalogHash] = catalogHash;
                settings[ServerSettings.AdminKey] ??= RandomNumberGenerator.GetHexString(AdminKeyLength, lowercase: true);
                settings[ServerSettings.DatabasePassword] ??= RandomNumberGenerator.GetHexString(DatabasePasswordLength, lowercase: true);
                proxy.WriteTo(settings);
                await settings.SaveAsync(cancellationToken);

                if (wasBundled && proxy.Kind != ProxyKind.Bundled && !await StopBundledProxyAsync(compose, cancellationToken))
                {
                    return ExitCodes.Failed;
                }

                return await StartAsync(compose, server, proxy, localPort, settings, gameDate, cancellationToken);
            });
        }

        private void CheckGameDate(string? gameDate)
        {
            if (gameDate is null || IsReplay(gameDate) || string.Equals(gameDate, GameDateChange.Today, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!DateOnly.TryParseExact(gameDate, GameDateChange.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                throw new OperatorException($"--game-date must be a date such as 2022-06-12, {GameDateChange.Today} or {Replay}, not {gameDate}.");
            }

            var days = TodayDate().DayNumber - date.DayNumber;
            var weeks = (int)Math.Round(days / (double)DaysInWeek, MidpointRounding.AwayFromZero);
            if (weeks is < 0 or > MaxShiftWeeks)
            {
                throw new OperatorException($"--game-date must be a date from the last hundred years and not in the future, not {gameDate}.");
            }
        }

        private static bool IsReplay(string gameDate) => string.Equals(gameDate, Replay, StringComparison.OrdinalIgnoreCase);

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
            var key = Path.GetFullPath(ServerFolder.ResponseKeyInDataFolder, dataFolder);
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
                _server.Originals,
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
            var originals = _server.Originals;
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

        private string[] ComposeArguments(string compose) => ["compose", "--project-directory", _folder, "--file", compose];

        private async Task<bool> StopBundledProxyAsync(string compose, CancellationToken cancellationToken)
        {
            await output.WriteLineAsync("Stopping Gareth's proxy, which this address does not use.");
            var result = await processes.RunAsync(
                "docker", [.. ComposeArguments(compose), "--profile", ServerProxy.BundledProfile, "rm", "--stop", "--force", "proxy"], output, cancellationToken);
            if (!result.Succeeded)
            {
                await output.WriteLineAsync("Docker could not stop the proxy. Its own message is above.");
            }

            return result.Succeeded;
        }

        private async Task<int> StartAsync(
            string compose, ServerAddress server, ServerProxy proxy, int port, ServerSettings settings, string? gameDate, CancellationToken cancellationToken)
        {
            var isFromSource = files.FileExists(Path.Combine(_folder, "Dockerfile"));
            await output.WriteLineAsync(isFromSource
                ? "Building and starting the server. The first time takes a few minutes."
                : "Downloading and starting the server. The first time takes a few minutes.");
            var database = new ServerDatabase(processes, _server, output);
            await database.StartAsync(cancellationToken);
            await database.EnsureUserAsync(cancellationToken);

            string[] arguments = [.. ComposeArguments(compose), "up", "--detach"];
            var result = await processes.RunAsync("docker", isFromSource ? [.. arguments, "--build"] : arguments, output, cancellationToken);
            if (!result.Succeeded)
            {
                await output.WriteLineAsync("Docker could not start the server. Its own message is above. Is Docker running?");
                return ExitCodes.Failed;
            }

            if (!await web.AnswersWithinAsync($"{ServerProxy.LocalUrlFor(settings, port)}/maintenance", StartTimeout, cancellationToken))
            {
                await output.WriteLineAsync("The server started but does not answer. Run docker compose logs server to see why.");
                return ExitCodes.Failed;
            }

            var calendar = await GameCalendarAsync(AdminPortOf(settings), settings[ServerSettings.AdminKey]!, gameDate, cancellationToken);
            await WriteResultAsync(server, proxy, ServerProxy.TargetFor(settings, port), port, settings[ServerSettings.DashboardPort], calendar, cancellationToken);
            return calendar is null && gameDate is not null ? ExitCodes.Failed : ExitCodes.Succeeded;
        }

        private static int AdminPortOf(ServerSettings settings) =>
            int.TryParse(settings[ServerSettings.AdminPort], NumberStyles.None, CultureInfo.InvariantCulture, out var adminPort) ? adminPort : DefaultAdminPort;

        private async Task<GameCalendarStatus?> GameCalendarAsync(int port, string adminKey, string? gameDate, CancellationToken cancellationToken)
        {
            var server = $"http://127.0.0.1:{port}";
            var headers = new Dictionary<string, string> { [AdminHeaders.ApiKey] = adminKey };
            var reply = gameDate switch
            {
                null => await web.SendAsync(HttpMethod.Get, $"{server}/{AdminRoutes.Calendar}", headers, null, cancellationToken),
                _ when IsReplay(gameDate) => await web.SendAsync(HttpMethod.Put, $"{server}/{AdminRoutes.CalendarReplay}", headers, null, cancellationToken),
                _ => await web.SendAsync(
                    HttpMethod.Put, $"{server}/{AdminRoutes.Calendar}", headers, JsonSerializer.Serialize(new GameDateChange(gameDate), JsonOptions), cancellationToken),
            };

            if (reply.Succeeded)
            {
                return JsonSerializer.Deserialize<GameCalendarStatus>(reply.Body, JsonOptions);
            }

            if (gameDate is not null)
            {
                await output.WriteLineAsync($"The server did not take the game date {gameDate}: {ReasonOf(reply)}");
            }

            return null;
        }

        private static string ReasonOf(WebReply reply)
        {
            try
            {
                using var problem = JsonDocument.Parse(reply.Body);
                return problem.RootElement.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text
                    ? text
                    : problem.RootElement.GetProperty("title").GetString() ?? reply.Body;
            }
            catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return reply.StatusCode == 0 ? reply.Body : $"it answered {reply.StatusCode}.";
            }
        }

        private async Task WriteResultAsync(
            ServerAddress server, ServerProxy proxy, string target, int port, string? dashboardPort, GameCalendarStatus? calendar, CancellationToken cancellationToken)
        {
            await output.WriteLineAsync();
            await output.WriteLineAsync("The server is running.");
            await output.WriteLineAsync($"  For phones  {server.BaseUrl}");
            await output.WriteLineAsync($"  Dashboard   http://localhost:{dashboardPort ?? DefaultDashboardPort.ToString(CultureInfo.InvariantCulture)} (only on this computer)");
            if (calendar is { WeeksBack: > 0 })
            {
                var how = calendar.StartsOverAt is null ? $"{calendar.WeeksBack} weeks back" : "replaying the original year";
                await output.WriteLineAsync(
                    $"  Game date   {calendar.GameDate.ToString(GameDateChange.DateFormat, CultureInfo.InvariantCulture)} ({how}; change it on the dashboard's Game date page)");
            }

            if (proxy.Kind == ProxyKind.Bundled)
            {
                await output.WriteLineAsync($"  Proxy       Gareth's own, with a certificate for {proxy.Domain}");
            }
            else if (proxy.Kind == ProxyKind.Own)
            {
                await output.WriteLineAsync($"  Proxy       yours: pass requests for {server.BaseUrl} to {target}, keeping their Host header");
            }

            var timeout = proxy.Kind == ProxyKind.Bundled ? CertificateTimeout : AddressTimeout;
            if (!server.IsThePhoneItself && !await web.AnswersWithinAsync($"{server.BaseUrl}/maintenance", timeout, cancellationToken))
            {
                await output.WriteLineAsync();
                await output.WriteLineAsync($"WARNING: {server.BaseUrl} did not answer from this computer. Phones may not reach it either.");
                await output.WriteLineAsync(proxy.Kind switch
                {
                    ProxyKind.Bundled => $"         Point {proxy.Domain} at this computer, and forward ports 80 and 443 to it on your router. The proxy needs both\n"
                        + "         to get a certificate: docker compose logs proxy says why it could not.",
                    ProxyKind.Own => $"         Check that your proxy passes requests for it to {target}.",
                    _ => $"         Allow port {port} through this computer's firewall and, for the internet, forward it on your router.",
                });
                await output.WriteLineAsync("         Some routers only answer from outside: open that address with /maintenance at the end on a phone to be sure.");
            }

            await output.WriteLineAsync();
            await output.WriteLineAsync("Next, build the game for this address with patch, then put it on a connected phone with deploy.");
        }
    }
}
