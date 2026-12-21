using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Commands;

public sealed class StartCommandTests : IDisposable
{
    private const string Address = "http://203.0.113.7:9000";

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
            .And.Contain($"GARETH_APK='{_apk}'").And.ContainMatch("GARETH_ADMIN_KEY=????????????????????????????????????????????????");

        Then("I expect Docker to be asked for the released images");
        _docker.Commands.Should().Equal(
            $"docker compose --project-directory {_directory.Path} --file {Path.Combine(_directory.Path, "compose.yaml")} up --detach");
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
        _docker.Commands.Should().ContainSingle().Which.Should().EndWith("up --detach --build");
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
    [InlineData("fails", "fails", "Docker could not start the server.")]
    [InlineData("starts a server that does not answer", "silent", "Run docker compose logs server to see why.")]
    public async Task Test10(string _, string problem, string expected)
    {
        Given("Docker with that problem");
        var docker = new StubProcessProvider(_ => problem switch
        {
            "missing" => throw new ProgramNotFoundException("docker", new FileNotFoundException()),
            "fails" => new ProcessResult(1, string.Empty),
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

        When("I start it again");
        var (exitCode, output) = await StartAsync();

        Then("I expect it to fail, say what to do and start nothing more");
        exitCode.Should().Be(1);
        output.Should().Contain("There is no APK in ")
            .And.Contain($"Put your APK of the game in {Path.Combine(_directory.Path, "data", "originals")} and start again.");
        _docker.Commands.Should().ContainSingle();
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

    [Fact(DisplayName = "Start should shift the game's calendar to the nearest whole week before the game date, remember it, and say the date the game shows")]
    public async Task Test14()
    {
        When("I start with a game date in June 2022, on a Monday in December 2026");
        var (exitCode, output) = await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", "2022-06-12");

        Then("I expect 235 weeks back, which shows Monday 13 June 2022, remembered for the next start");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  Game date   2022-06-13 (235 weeks back; start with --game-date today to end it)");
        (await SettingsAsync()).Should().Contain("GARETH_CALENDAR_SHIFT_WEEKS=235");
    }

    [Fact(DisplayName = "Start should keep the game date when started again without the option")]
    public async Task Test17()
    {
        Given("a server shifted to 2022");
        await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", "2022-06-12");

        When("I start again without the option");
        var (exitCode, output) = await StartAsync();

        Then("I expect the same game date");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  Game date   2022-06-13");
    }

    [Fact(DisplayName = "Start should go back to the real date when the game date is today")]
    public async Task Test15()
    {
        Given("a server shifted to 2022");
        await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", "2022-06-12");

        When("I start with the game date today");
        var (exitCode, output) = await StartAsync("--game-date", "today");

        Then("I expect no shift, and no game date shown");
        exitCode.Should().Be(0, output);
        output.Should().NotContain("Game date");
        (await SettingsAsync()).Should().Contain("GARETH_CALENDAR_SHIFT_WEEKS=");
    }

    [Theory(DisplayName = "Start should fail and say why when the game date is ")]
    [InlineData("not a date", "12/06/2022", "--game-date must be a date such as 2022-06-12, or today, not 12/06/2022.")]
    [InlineData("in the future", "2027-01-01", "--game-date must be a date from the last hundred years and not in the future, not 2027-01-01.")]
    [InlineData("over a hundred years ago", "1900-01-01", "--game-date must be a date from the last hundred years and not in the future, not 1900-01-01.")]
    public async Task Test16(string _, string gameDate, string expected)
    {
        When("I start with that game date");
        var (exitCode, output) = await StartAsync("--address", Address, "--apk", _apk, "--device-data", _deviceData, "--game-date", gameDate);

        Then("I expect a failure that says what to give, and Docker not asked");
        exitCode.Should().NotBe(0);
        output.Should().Contain(expected);
        _docker.Commands.Should().BeEmpty();
    }

    public void Dispose() => _directory.Dispose();

    private string DataFile(params string[] path) => Path.Combine([_directory.Path, "data", "server", .. path]);

    private Task<string[]> SettingsAsync() => File.ReadAllLinesAsync(_settings, TestContext.Current.CancellationToken);

    private Task<(int ExitCode, string Output)> StartAsync(params string[] arguments) => StartAsync(_docker, new StubWebProvider(_ => true), arguments);

    private Task<(int ExitCode, string Output)> StartAsync(IProcessProvider docker, IWebProvider web, params string[] arguments) =>
        ToolRunner.RunAsync(_knownApks, ClientPatches.ByVersion, SyntheticOriginals.Sources, docker, web, ["start", "--settings", _settings, .. arguments]);
}
