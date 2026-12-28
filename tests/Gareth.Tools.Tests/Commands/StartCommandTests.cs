using Gareth.Tools.Database;
using Gareth.Tools.Settings;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Commands;

public sealed class StartCommandTests : IDisposable
{
    private const string Address = "http://203.0.113.7:9000";
    private const string Domain = "https://174-182-239-192.sslip.io";
    private const string Shifted = """{"weeksBack":235,"gameDate":"2022-06-13","events":[]}""";

    private readonly TemporaryDirectory _directory = new();
    private readonly StubProcessProvider _docker = new(_ => new ProcessResult(0, string.Empty));
    private readonly string _settings;
    private readonly string _apk;
    private readonly string _deviceData;
    private readonly KnownApk[] _knownApks;

    public StartCommandTests()
    {
        _settings = Path.Combine(_directory.Path, ".env");
        _directory.Write("compose.yaml", "services:");
        _apk = Path.Combine(_directory.Path, "my game.apk");
        _deviceData = Path.Combine(_directory.Path, "my-backup.zip");
        var apk = SyntheticApk.Create(SyntheticOriginals.ApkEntries());
        File.WriteAllBytes(_apk, apk);
        File.WriteAllBytes(_deviceData, SyntheticApk.Create(SyntheticOriginals.DeviceDataEntries()));
        _knownApks = [KnownApkFactory.For(SyntheticApk.Version, "game.apk", apk)];
    }

    [Fact(DisplayName = "Start should make the key, the data and the settings, and start the server when given an APK, a backup and an address")]
    public async Task Test1()
    {
        When("I start a server for the first time");
        var (exitCode, output) = await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect it to succeed and say where the server is and what comes next");
        exitCode.Should().Be(0, output);
        output.Should().Contain("The server is running.").And.Contain($"  For phones  {Address}").And.Contain("http://localhost:5107")
            .And.Contain("with patch, then put it on a connected phone with deploy").And.NotContain("WARNING").And.NotContain("Game:CatalogHash");

        Then("I expect the key and the data");
        File.Exists(DataFile("keys", "response-signing.pem")).Should().BeTrue();
        File.Exists(DataFile("master", "MasterThing.json")).Should().BeTrue();
        File.Exists(DataFile("cdn", "Android", "cccc", "one.bundle")).Should().BeTrue();

        Then("I expect the settings, with a random admin key");
        var settings = await SettingsAsync();
        settings.Should().Contain($"GARETH_ADDRESS={Address}").And.Contain("GARETH_PORT=9000").And.Contain("GARETH_CATALOG_HASH=dddd")
            .And.Contain($"GARETH_APK='{_apk}'").And.ContainMatch("GARETH_ADMIN_KEY=????????????????????????????????????????????????")
            .And.ContainMatch("GARETH_DATABASE_PASSWORD=????????????????????????????????");

        Then("I expect the database started and its user made sure of, then Docker asked for the released images");
        var compose = $"docker compose --project-directory {_directory.Path} --file {Path.Combine(_directory.Path, "compose.yaml")}";
        _docker.Commands.Should().Equal(
            $"{compose} up --detach --wait mongodb",
            $"{compose} exec -T mongodb mongosh --quiet --eval {ServerDatabase.EnsureUserScript}",
            $"{compose} up --detach");
    }

    [Fact(DisplayName = "Start should need no options and keep the settings when the server was started before")]
    public async Task Test2()
    {
        Given("a server that was started once, whose originals are gone");
        await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData, "--port", "9100");
        var before = await SettingsAsync();
        File.Delete(_apk);
        File.Delete(_deviceData);

        When("I start it again");
        var (exitCode, output) = await StartAsync();

        Then("I expect the same data and settings to be used");
        exitCode.Should().Be(0, output);
        output.Should().Contain("Using the data already built in");
        before.Should().Contain("GARETH_PORT=9100");
        (await SettingsAsync()).Should().Equal(before);
    }

    [Theory(DisplayName = "Start should choose the port when the address is ")]
    [InlineData("http with a port", "http://play.example:9000", "9000")]
    [InlineData("http without a port", "http://play.example", "80")]
    [InlineData("https, which a proxy answers", "https://play.example", "8900")]
    public async Task Test3(string _, string address, string expectedPort)
    {
        When("I start a server at that address");
        var (exitCode, output) = await StartAsync("--address", address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect that port");
        exitCode.Should().Be(0, output);
        (await SettingsAsync()).Should().Contain($"GARETH_PORT={expectedPort}");
    }

    [Fact(DisplayName = "Start should build the images from source when run in a clone of the repository")]
    public async Task Test4()
    {
        Given("a folder with the Dockerfile");
        _directory.Write("Dockerfile", "FROM scratch");

        When("I start");
        var (exitCode, output) = await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect Docker to build");
        exitCode.Should().Be(0, output);
        _docker.Commands.Should().HaveCount(3).And.ContainSingle(command => command.EndsWith("up --detach --build", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Start should warn but succeed when the server answers here and not at its address")]
    public async Task Test5()
    {
        Given("an address that is not reachable");
        var web = new StubWebProvider(url => url == "http://127.0.0.1:9000/maintenance");

        When("I start");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect a warning about the port");
        exitCode.Should().Be(0, output);
        output.Should().Contain($"WARNING: {Address} did not answer from this computer.").And.Contain("Allow port 9000 through this computer's firewall");
    }

    [Fact(DisplayName = "Start should not check the address when it is the phone's own, for playing over USB")]
    public async Task Test6()
    {
        Given("a server that only answers here");
        var asked = new List<string>();
        var web = new StubWebProvider(url =>
        {
            asked.Add(url);
            return true;
        });

        When("I start for USB");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", "http://127.0.0.1:8900", "--apk", _apk, "--device-data", _deviceData);

        Then("I expect only the wait for the server to start");
        exitCode.Should().Be(0, output);
        asked.Should().ContainSingle();
    }

    [Theory(DisplayName = "Start should fail and say why when ")]
    [InlineData("there is no address yet", null, "Say where phones will reach this server with --address")]
    [InlineData("the address is not one", "play.example", "must be an http:// or https:// address")]
    public async Task Test7(string _, string? address, string expected)
    {
        When("I start");
        var (exitCode, output) = await StartAsync([.. address is null ? Array.Empty<string>() : ["--address", address], "--apk", _apk, "--device-data", _deviceData]);

        Then("I expect it to fail, say why and start nothing");
        exitCode.Should().Be(1);
        output.Should().Contain(expected);
        _docker.Commands.Should().BeEmpty();
    }

    [Fact(DisplayName = "Start should fail when the folder has no compose.yaml")]
    public async Task Test8()
    {
        Given("a folder without it");
        File.Delete(Path.Combine(_directory.Path, "compose.yaml"));

        When("I start");
        var (exitCode, output) = await StartAsync("--address", Address);

        Then("I expect it to say where to run");
        exitCode.Should().Be(1);
        output.Should().Contain("There is no compose.yaml in ").And.Contain("Run this in the folder that has it.");
    }

    [Fact(DisplayName = "Start should fail without starting anything when there are no originals")]
    public async Task Test9()
    {
        When("I start with only an address");
        var (exitCode, output) = await StartAsync("--address", Address);

        Then("I expect it to fail and say what is missing");
        exitCode.Should().Be(1);
        output.Should().Contain("There is no APK in ");
        _docker.Commands.Should().BeEmpty();
    }

    [Theory(DisplayName = "Start should fail and say what to do when Docker ")]
    [InlineData("is not installed", "missing", "Docker was not found.")]
    [InlineData("fails", "fails", "Docker could not start the database.")]
    [InlineData("fails to start the server", "server fails", "Docker could not start the server.")]
    [InlineData("starts a server that does not answer", "silent", "Run docker compose logs server to see why.")]
    public async Task Test10(string _, string problem, string expected)
    {
        Given("Docker with that problem");
        var docker = new StubProcessProvider(command => problem switch
        {
            "missing" => throw new ProgramNotFoundException("docker", new FileNotFoundException()),
            "fails" => new ProcessResult(1, string.Empty),
            "server fails" when command.EndsWith("up --detach", StringComparison.Ordinal) => new ProcessResult(1, string.Empty),
            _ => new ProcessResult(0, string.Empty),
        });

        When("I start");
        var (exitCode, output) = await StartAsync(docker, new StubWebProvider(_ => false), "--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect it to fail and say what to do");
        exitCode.Should().Be(1);
        output.Should().Contain(expected);
    }

    [Theory(DisplayName = "Start should read only the missing tables' data from the APK when an older version built the data, and the APK is ")]
    [InlineData("where it was", false)]
    [InlineData("moved to the originals folder", true)]
    public async Task Test11(string _, bool isMoved)
    {
        Given("a server without one of the tables, whose device data is gone");
        await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData);
        var before = await SettingsAsync();
        File.Delete(DataFile("master", "MasterThing.json"));
        File.Delete(_deviceData);
        if (isMoved)
        {
            var originals = Directory.CreateDirectory(Path.Combine(_directory.Path, "data", "originals"));
            File.Move(_apk, Path.Combine(originals.FullName, "game.apk"));
        }

        When("I start it again");
        var (exitCode, output) = await StartAsync();

        Then("I expect the table to be built and the rest to be used as it was");
        exitCode.Should().Be(0, output);
        output.Should().Contain("This version of Gareth needs more of the game's data than was built before.")
            .And.Contain("MasterThing: 2 rows").And.Contain("Using the data already built in").And.Contain("The server is running.");
        File.Exists(DataFile("master", "MasterThing.json")).Should().BeTrue();
        (await SettingsAsync()).Should().Equal(before);
    }

    [Fact(DisplayName = "Start should fail and say where to put the APK when the data lacks a table and the APK is gone")]
    public async Task Test12()
    {
        Given("a server without one of the tables, whose APK is gone");
        await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData);
        File.Delete(DataFile("master", "MasterThing.json"));
        File.Delete(_apk);
        _docker.Commands.Clear();

        When("I start it again");
        var (exitCode, output) = await StartAsync();

        Then("I expect it to fail, say what to do and start nothing more");
        exitCode.Should().Be(1);
        output.Should().Contain("There is no APK in ")
            .And.Contain($"Put your APK of the game in {Path.Combine(_directory.Path, "data", "originals")} and start again.");
        _docker.Commands.Should().BeEmpty();
    }

    [Theory(DisplayName = "Start should read the tables again from the APK when the data was built ")]
    [InlineData("with other columns than this version reads", "MasterThing: ReleaseLabel Text 0\n")]
    [InlineData("before the columns were recorded", null)]
    public async Task Test13(string _, string? layouts)
    {
        Given("a server whose data was built with other columns, whose device data is gone");
        await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData);
        var before = await SettingsAsync();
        var marker = DataFile("master", "layouts.txt");
        if (layouts is null)
        {
            File.Delete(marker);
        }
        else
        {
            await File.WriteAllTextAsync(marker, layouts, TestContext.Current.CancellationToken);
        }

        File.Delete(_deviceData);

        When("I start it again");
        var (exitCode, output) = await StartAsync();

        Then("I expect the tables to be built again, the columns recorded, and the rest to be used as it was");
        exitCode.Should().Be(0, output);
        output.Should().Contain("This version of Gareth needs more of the game's data than was built before.")
            .And.Contain("MasterThing: 2 rows").And.Contain("The server is running.");
        (await File.ReadAllTextAsync(marker, TestContext.Current.CancellationToken)).Should().NotBe(layouts).And.Contain("MasterThing: ");
        (await SettingsAsync()).Should().Equal(before);
    }

    [Fact(DisplayName = "Start should ask the server to show the game date, and say the date the game shows")]
    public async Task Test14()
    {
        Given("a server that shows the game 235 weeks back when asked");
        var web = new StubWebProvider(_ => true, _ => new WebReply(200, Shifted));

        When("I start with a game date in June 2022");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", "2022-06-12");

        Then("I expect the date put to the server with the admin key, and the date the game shows");
        exitCode.Should().Be(0, output);
        var adminKey = (await SettingsAsync()).Single(line => line.StartsWith("GARETH_ADMIN_KEY=", StringComparison.Ordinal))["GARETH_ADMIN_KEY=".Length..];
        web.Sent.Should().ContainSingle().Which.Should().Match<SentWebRequest>(sent =>
            sent.Method == HttpMethod.Put
            && sent.Url == "http://127.0.0.1:8901/admin/calendar"
            && sent.Headers["X-Admin-Key"] == adminKey
            && sent.Json == """{"gameDate":"2022-06-12"}""");
        output.Should().Contain("  Game date   2022-06-13 (235 weeks back; change it on the dashboard's Game date page)");
    }

    [Fact(DisplayName = "Start should go back to the real date when the game date is today")]
    public async Task Test15()
    {
        Given("a server that shows the game today's date when asked");
        var web = new StubWebProvider(_ => true);

        When("I start with the game date today");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", "today");

        Then("I expect today put to the server, and no game date shown");
        exitCode.Should().Be(0, output);
        web.Sent.Should().ContainSingle().Which.Json.Should().Be("""{"gameDate":"today"}""");
        output.Should().NotContain("Game date");
    }

    [Theory(DisplayName = "Start should fail and say why when the game date is ")]
    [InlineData("not a date", "12/06/2022", "--game-date must be a date such as 2022-06-12, today or replay, not 12/06/2022.")]
    [InlineData("in the future", "2027-01-01", "--game-date must be a date from the last hundred years and not in the future, not 2027-01-01.")]
    [InlineData("over a hundred years ago", "1900-01-01", "--game-date must be a date from the last hundred years and not in the future, not 1900-01-01.")]
    public async Task Test16(string _, string gameDate, string expected)
    {
        Given("a server");
        var web = new StubWebProvider(_ => true);

        When("I start with that game date");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", gameDate);

        Then("I expect a failure that says what to give, with neither Docker nor the server asked");
        exitCode.Should().NotBe(0);
        output.Should().Contain(expected);
        _docker.Commands.Should().BeEmpty();
        web.Sent.Should().BeEmpty();
    }

    [Fact(DisplayName = "Start should say the game date the server keeps when started without the option")]
    public async Task Test17()
    {
        Given("a server that keeps a game date 235 weeks back");
        var web = new StubWebProvider(_ => true, _ => new WebReply(200, Shifted));

        When("I start without the option");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect the date asked for, not changed, and shown");
        exitCode.Should().Be(0, output);
        web.Sent.Should().ContainSingle().Which.Method.Should().Be(HttpMethod.Get);
        output.Should().Contain("  Game date   2022-06-13");
    }

    [Theory(DisplayName = "Start should fail and give the server's reason when it does not take the game date, when it answers ")]
    [InlineData("with a detail", 400, """{"title":"Out of range","detail":"No such date."}""", "No such date.")]
    [InlineData("with only a title", 400, """{"title":"Out of range"}""", "Out of range")]
    [InlineData("with something that is not a problem", 500, "oops", "it answered 500.")]
    [InlineData("with a problem without a title", 400, """{"status":400}""", "it answered 400.")]
    [InlineData("not at all", 0, "Connection refused", "Connection refused")]
    public async Task Test18(string _, int statusCode, string body, string expectedReason)
    {
        Given("a server that does not take the game date");
        var web = new StubWebProvider(_ => true, _ => new WebReply(statusCode, body));

        When("I start with a game date");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", "2022-06-12");

        Then("I expect a failure with the reason, and no game date shown");
        exitCode.Should().NotBe(0);
        output.Should().Contain($"The server did not take the game date 2022-06-12: {expectedReason}").And.NotContain("  Game date");
    }

    [Fact(DisplayName = "Start should succeed without saying a game date when the server cannot say it")]
    public async Task Test19()
    {
        Given("a server that fails to say its game date");
        var web = new StubWebProvider(_ => true, _ => new WebReply(500, string.Empty));

        When("I start without the option");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect it to succeed and say nothing of the game date");
        exitCode.Should().Be(0, output);
        output.Should().Contain("The server is running.").And.NotContain("Game date");
    }

    [Fact(DisplayName = "Start should run Gareth's proxy for the domain and keep the game port on this computer when the address is https")]
    public async Task Test20()
    {
        When("I start a server at an https address");
        var (exitCode, output) = await StartAsync("--address", Domain, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect the proxy's profile, the domain, the game port on this computer only, and the proxy networks trusted");
        exitCode.Should().Be(0, output);
        (await SettingsAsync()).Should().Contain("COMPOSE_PROFILES=https").And.Contain("GARETH_DOMAIN=174-182-239-192.sslip.io")
            .And.Contain("GARETH_BIND_ADDRESS=127.0.0.1").And.Contain($"GARETH_TRUSTED_PROXIES='{ServerProxy.PrivateNetworks}'")
            .And.NotContain(line => line.StartsWith("GARETH_PROXY=", StringComparison.Ordinal));
        output.Should().Contain($"  For phones  {Domain}").And.Contain("  Proxy       Gareth's own, with a certificate for 174-182-239-192.sslip.io");
    }

    [Fact(DisplayName = "Start should say to forward ports 80 and 443 when the https address does not answer")]
    public async Task Test21()
    {
        Given("an https address that does not answer");
        var web = new StubWebProvider(url => url.StartsWith("http://127.0.0.1", StringComparison.Ordinal));

        When("I start");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Domain, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect a warning about the domain and both ports");
        exitCode.Should().Be(0, output);
        output.Should().Contain($"WARNING: {Domain} did not answer from this computer.")
            .And.Contain("forward ports 80 and 443 to it on your router").And.Contain("docker compose logs proxy");
    }

    [Fact(DisplayName = "Start should fail and say why when an https address has a port and no proxy of the operator's own")]
    public async Task Test22()
    {
        When("I start at an https address with a port");
        var (exitCode, output) = await StartAsync("--address", "https://play.example.net:8443", "--apk", _apk, "--device-data", _deviceData);

        Then("I expect it to fail, say how to fix it and start nothing");
        exitCode.Should().Be(1);
        output.Should().Contain("Gareth's own proxy answers https on port 443").And.Contain("--own-proxy");
        _docker.Commands.Should().BeEmpty();
    }

    [Fact(DisplayName = "Start should run no proxy, remember the operator's own and keep the game port on this computer when given --own-proxy")]
    public async Task Test23()
    {
        Given("a server started behind the operator's own proxy");
        var (_, first) = await StartAsync("--address", "https://play.example.net:8443", "--own-proxy", "--apk", _apk, "--device-data", _deviceData);

        When("I start it again with no options");
        var (exitCode, output) = await StartAsync();

        Then("I expect the own proxy remembered, with no profile or domain");
        exitCode.Should().Be(0, output);
        first.Should().Contain("  Proxy       yours: pass requests for https://play.example.net:8443 to http://127.0.0.1:8900");
        (await SettingsAsync()).Should().Contain("GARETH_PROXY=own").And.Contain("GARETH_BIND_ADDRESS=127.0.0.1")
            .And.NotContain(line => line.StartsWith("COMPOSE_PROFILES=", StringComparison.Ordinal) || line.StartsWith("GARETH_DOMAIN=", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Start should stop Gareth's proxy and publish the game port again when an https server moves to an http address")]
    public async Task Test24()
    {
        Given("a server started at an https address");
        await StartAsync("--address", Domain, "--apk", _apk, "--device-data", _deviceData);
        _docker.Commands.Clear();

        When("I start it at an http address");
        var (exitCode, output) = await StartAsync("--address", Address);

        Then("I expect the proxy removed before the server starts, and no proxy settings left");
        exitCode.Should().Be(0, output);
        _docker.Commands.Should().HaveCount(4);
        _docker.Commands[0].Should().EndWith("--profile https rm --stop --force proxy");
        _docker.Commands[^1].Should().EndWith("up --detach");
        (await SettingsAsync()).Should().NotContain(line =>
            line.StartsWith("COMPOSE_PROFILES=", StringComparison.Ordinal)
            || line.StartsWith("GARETH_DOMAIN=", StringComparison.Ordinal)
            || line.StartsWith("GARETH_BIND_ADDRESS=", StringComparison.Ordinal)
            || line.StartsWith("GARETH_TRUSTED_PROXIES=", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Start should reach the admin API on the admin port the settings give")]
    public async Task Test25()
    {
        Given("settings with another admin port");
        await File.WriteAllTextAsync(_settings, "GARETH_ADMIN_PORT=9901\n", TestContext.Current.CancellationToken);
        var web = new StubWebProvider(_ => true);

        When("I start");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect the game date asked for on that port");
        exitCode.Should().Be(0, output);
        web.Sent.Should().ContainSingle().Which.Url.Should().Be("http://127.0.0.1:9901/admin/calendar");
    }

    [Fact(DisplayName = "Start should keep the database password when the server was started before")]
    public async Task Test26()
    {
        Given("a server started once");
        await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData);
        var password = (await SettingsAsync()).Single(line => line.StartsWith("GARETH_DATABASE_PASSWORD=", StringComparison.Ordinal));

        When("I start it again");
        await StartAsync();

        Then("I expect the same password");
        (await SettingsAsync()).Should().Contain(password);
    }

    [Fact(DisplayName = "Start should fail, say to put the old password back and not start the server when the database has its user with another password")]
    public async Task Test27()
    {
        Given("a database whose user has another password");
        var docker = new StubProcessProvider(command => command.Contains("mongosh", StringComparison.Ordinal)
            ? new ProcessResult(ServerDatabase.WrongPasswordExitCode, "Command createUser requires authentication")
            : new ProcessResult(0, string.Empty));

        When("I start");
        var (exitCode, output) = await StartAsync(docker, new StubWebProvider(_ => true), "--address", Address, "--apk", _apk, "--device-data", _deviceData);

        Then("I expect it to fail, say what to do, and leave the server stopped");
        exitCode.Should().Be(1);
        output.Should().Contain("with another password than GARETH_DATABASE_PASSWORD in .env. Put back the password it had");
        docker.Commands.Should().NotContain(command => command.EndsWith("up --detach", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Start should keep the port it remembered when an http server moves to an https address")]
    public async Task Test28()
    {
        Given("a server that was started at an http address on port 8910");
        await StartAsync("--address", "http://play.example:8910", "--apk", _apk, "--device-data", _deviceData);

        When("I start it at an https address");
        var (exitCode, output) = await StartAsync("--address", Domain);

        Then("I expect the server to keep port 8910");
        exitCode.Should().Be(0, output);
        (await SettingsAsync()).Should().Contain("GARETH_PORT=8910");
    }

    [Fact(DisplayName = "Start should keep the bind address and trusted networks the operator set, and check the server there, when their own proxy is on another machine")]
    public async Task Test29()
    {
        Given("a server behind the operator's own proxy, whose settings name a network address and the proxy's network");
        await StartAsync("--address", Domain, "--own-proxy", "--apk", _apk, "--device-data", _deviceData);
        var lines = (await SettingsAsync())
            .Select(line => line.StartsWith("GARETH_BIND_ADDRESS=", StringComparison.Ordinal) ? "GARETH_BIND_ADDRESS=192.168.1.20"
                : line.StartsWith("GARETH_TRUSTED_PROXIES=", StringComparison.Ordinal) ? "GARETH_TRUSTED_PROXIES=192.168.1.5/32"
                : line);
        await File.WriteAllLinesAsync(_settings, lines, TestContext.Current.CancellationToken);
        var web = new StubWebProvider(url => !url.StartsWith("http://127.0.0.1:8900", StringComparison.Ordinal));

        When("I start it again");
        var (exitCode, output) = await StartAsync(_docker, web);

        Then("I expect both settings kept, the server checked at that address, and the proxy told to use it");
        exitCode.Should().Be(0, output);
        (await SettingsAsync()).Should().Contain("GARETH_BIND_ADDRESS=192.168.1.20").And.Contain("GARETH_TRUSTED_PROXIES=192.168.1.5/32");
        output.Should().Contain($"  Proxy       yours: pass requests for {Domain} to http://192.168.1.20:8900, keeping their Host header");
    }

    [Fact(DisplayName = "Start should keep a bind address the operator set when a server behind a proxy moves to an http address")]
    public async Task Test30()
    {
        Given("a server at an https address whose settings name a network address");
        await StartAsync("--address", Domain, "--apk", _apk, "--device-data", _deviceData);
        var lines = (await SettingsAsync())
            .Select(line => line.StartsWith("GARETH_BIND_ADDRESS=", StringComparison.Ordinal) ? "GARETH_BIND_ADDRESS=192.168.1.20" : line);
        await File.WriteAllLinesAsync(_settings, lines, TestContext.Current.CancellationToken);

        When("I start it at an http address");
        var (exitCode, output) = await StartAsync("--address", Address);

        Then("I expect the operator's bind address kept and start's own trusted networks removed");
        exitCode.Should().Be(0, output);
        (await SettingsAsync()).Should().Contain("GARETH_BIND_ADDRESS=192.168.1.20")
            .And.NotContain(line => line.StartsWith("GARETH_TRUSTED_PROXIES=", StringComparison.Ordinal));
    }

    [Theory(DisplayName = "Start should replay the original year when the game date is ")]
    [InlineData("replay")]
    [InlineData("Replay")]
    public async Task Test31(string gameDate)
    {
        Given("a server that replays when asked");
        var web = new StubWebProvider(
            _ => true, _ => new WebReply(200, """{"weeksBack":242,"gameDate":"2022-05-02","events":[],"startsOverAt":"2028-01-03T06:00:00+00:00","harvests":[]}"""));

        When("I start with that game date");
        var (exitCode, output) = await StartAsync(_docker, web, "--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", gameDate);

        Then("I expect the replay put to the server with the admin key, and shown");
        exitCode.Should().Be(0, output);
        var adminKey = (await SettingsAsync()).Single(line => line.StartsWith("GARETH_ADMIN_KEY=", StringComparison.Ordinal))["GARETH_ADMIN_KEY=".Length..];
        web.Sent.Should().ContainSingle().Which.Should().Match<SentWebRequest>(sent =>
            sent.Method == HttpMethod.Put
            && sent.Url == "http://127.0.0.1:8901/admin/calendar/replay"
            && sent.Headers["X-Admin-Key"] == adminKey
            && sent.Json == null);
        output.Should().Contain("  Game date   2022-05-02 (replaying the original year; change it on the dashboard's Game date page)");
    }

    public void Dispose() => _directory.Dispose();

    private string DataFile(params string[] path) => Path.Combine([_directory.Path, "data", "server", .. path]);

    private Task<string[]> SettingsAsync() => File.ReadAllLinesAsync(_settings, TestContext.Current.CancellationToken);

    private Task<(int ExitCode, string Output)> StartAsync(params string[] arguments) => StartAsync(_docker, new StubWebProvider(_ => true), arguments);

    private Task<(int ExitCode, string Output)> StartAsync(IProcessProvider docker, IWebProvider web, params string[] arguments) =>
        ToolRunner.RunAsync(_knownApks, ClientPatches.ByVersion, SyntheticOriginals.Sources, docker, web, ["start", "--settings", _settings, .. arguments]);
}
