using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Commands;

public sealed class DeployCommandTests : IDisposable
{
    private const string OnePhone = "List of devices attached\nPHONE1\tdevice\n\n";

    private readonly TemporaryDirectory _directory = new();
    private readonly string _client;
    private readonly string _apk;
    private string _devices = OnePhone;
    private ProcessResult _install = new(0, "Success");
    private ProcessResult _reverse = new(0, string.Empty);
    private readonly StubProcessProvider _adb;

    public DeployCommandTests()
    {
        _client = Path.Combine(_directory.Path, "data", "client");
        Directory.CreateDirectory(_client);
        _apk = Path.Combine(_client, "game_gareth.apk");
        File.WriteAllText(_apk, "a patched APK");
        File.WriteAllText(Path.Combine(_client, "apk-signing.pem"), "a key");
        _adb = new StubProcessProvider(command => command switch
        {
            "adb devices" => new ProcessResult(0, _devices),
            _ when command.Contains(" install ", StringComparison.Ordinal) => _install,
            _ when command.Contains(" reverse ", StringComparison.Ordinal) => _reverse,
            _ => new ProcessResult(0, "Success"),
        });
    }

    [Fact(DisplayName = "Deploy should install the patched APK on the connected phone and say what address it needs to reach")]
    public async Task Test1()
    {
        Given("a server on the internet, and one phone");
        Settings("GARETH_ADDRESS=http://203.0.113.7:8900");

        When("I deploy");
        var (exitCode, output) = await DeployAsync();

        Then("I expect the APK to be installed over the one that is there, and nothing uninstalled");
        exitCode.Should().Be(0, output);
        _adb.Commands.Should().Equal("adb devices", $"adb -s PHONE1 install -r {_apk}");
        output.Should().Contain("Installed. Open the game on the phone, which must be able to reach http://203.0.113.7:8900.");
    }

    [Theory(DisplayName = "Deploy should connect the phone to the server over USB when the address is the phone's own and ")]
    [InlineData("the server uses another port", "\nGARETH_PORT=9100", "tcp:9100")]
    [InlineData("the server uses the same port", "", "tcp:8900")]
    public async Task Test2(string _, string port, string expected)
    {
        Given("a server for playing over USB");
        Settings("GARETH_ADDRESS=http://127.0.0.1:8900" + port);

        When("I deploy");
        var (exitCode, output) = await DeployAsync();

        Then("I expect the phone's port to lead to the server's");
        exitCode.Should().Be(0, output);
        _adb.Commands[^1].Should().Be($"adb -s PHONE1 reverse tcp:8900 {expected}");
        output.Should().Contain("connected to the server over USB");
    }

    [Fact(DisplayName = "Deploy should say so when the phone cannot be connected over USB")]
    public async Task Test3()
    {
        Given("a phone that refuses the connection");
        Settings("GARETH_ADDRESS=http://127.0.0.1:8900");
        _reverse = new ProcessResult(1, "error: closed");

        When("I deploy");
        var (_, output) = await DeployAsync();

        Then("I expect adb's message");
        output.Should().Contain("could not be connected to the server over USB: error: closed");
    }

    [Fact(DisplayName = "Deploy should stop and warn, without uninstalling, when the phone has the original game")]
    public async Task Test4()
    {
        Given("a phone with a game signed by someone else");
        _install = new ProcessResult(1, "Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE: signatures do not match]");

        When("I deploy");
        var (exitCode, output) = await DeployAsync();

        Then("I expect it to say what uninstalling would delete, and how to go on");
        exitCode.Should().Be(1);
        output.Should().Contain("WARNING: uninstalling it deletes the game's assets and progress from the phone.").And.Contain("run deploy again with --replace");
        _adb.Commands.Should().NotContain(command => command.Contains("uninstall", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Deploy should uninstall the game first when asked to with --replace")]
    public async Task Test5()
    {
        When("I deploy with --replace");
        var (exitCode, output) = await DeployAsync("--replace");

        Then("I expect it to uninstall, then install");
        exitCode.Should().Be(0, output);
        _adb.Commands.Should().Equal("adb devices", $"adb -s PHONE1 uninstall {KnownApks.Package}", $"adb -s PHONE1 install -r {_apk}");
        output.Should().Contain("Installed. Open the game on the phone.");
    }

    [Fact(DisplayName = "Deploy should show adb's message when the phone refuses the APK for another reason")]
    public async Task Test6()
    {
        Given("a phone without space");
        _install = new ProcessResult(1, "Failure [INSTALL_FAILED_INSUFFICIENT_STORAGE]");

        When("I deploy");
        var (exitCode, output) = await DeployAsync();

        Then("I expect it to fail with that message");
        exitCode.Should().Be(1);
        output.Should().Contain("INSTALL_FAILED_INSUFFICIENT_STORAGE");
    }

    [Theory(DisplayName = "Deploy should fail and say what to do when ")]
    [InlineData("no phone is connected", "", null, "No phone is connected.")]
    [InlineData("the phone has not allowed this computer", "PHONE1\tunauthorized", null, "accept the USB debugging question")]
    [InlineData("the phone is offline", "PHONE1\toffline", null, "The phone PHONE1 is not ready: offline.")]
    [InlineData("several phones are connected", "PHONE1\tdevice\nPHONE2\tdevice", null, "Several phones are connected: PHONE1, PHONE2. Choose one with --device.")]
    [InlineData("the named phone is not connected", "PHONE1\tdevice", "PHONE3", "The phone PHONE3 is not connected.")]
    public async Task Test7(string _, string devices, string? requested, string expected)
    {
        Given("those phones");
        _devices = "List of devices attached\n" + devices;

        When("I deploy");
        var (exitCode, output) = await DeployAsync(requested is null ? [] : ["--device", requested]);

        Then("I expect it to fail, say what to do and install nothing");
        exitCode.Should().Be(1);
        output.Should().Contain(expected);
        _adb.Commands.Should().Equal("adb devices");
    }

    [Fact(DisplayName = "Deploy should install on the named phone when several are connected")]
    public async Task Test8()
    {
        Given("two phones");
        _devices = "List of devices attached\nPHONE1\tdevice\nPHONE2\tdevice\n";

        When("I deploy to the second");
        var (exitCode, output) = await DeployAsync("--device", "PHONE2", "--apk", _apk);

        Then("I expect only that one to get it");
        exitCode.Should().Be(0, output);
        _adb.Commands[^1].Should().StartWith("adb -s PHONE2 install");
    }

    [Theory(DisplayName = "Deploy should fail and say what to do when the patched APK is ")]
    [InlineData("missing", 0, null, "Make one with patch.")]
    [InlineData("one of several", 2, null, "Choose one with --apk.")]
    [InlineData("named but does not exist", 1, "no.apk", "There is no file ")]
    public async Task Test9(string _, int count, string? requested, string expected)
    {
        Given("that many patched APKs");
        File.Delete(_apk);
        for (var index = 0; index < count; index++)
        {
            await File.WriteAllTextAsync(Path.Combine(_client, $"{index}_gareth.apk"), "a patched APK", TestContext.Current.CancellationToken);
        }

        When("I deploy");
        var (exitCode, output) = await DeployAsync(requested is null ? [] : ["--apk", requested]);

        Then("I expect it to fail and say what to do");
        exitCode.Should().Be(1);
        output.Should().Contain(expected);
    }

    [Fact(DisplayName = "Deploy should say where to get adb when it is not installed")]
    public async Task Test10()
    {
        Given("a computer without adb");
        var processes = new StubProcessProvider(_ => throw new ProgramNotFoundException("adb", new FileNotFoundException()));

        When("I deploy");
        var (exitCode, output) = await DeployAsync(processes);

        Then("I expect it to say where to get it");
        exitCode.Should().Be(1);
        output.Should().Contain("adb was not found. Install Platform Tools from ");
    }

    public void Dispose() => _directory.Dispose();

    private void Settings(string contents) => _directory.Write(".env", contents);

    private Task<(int ExitCode, string Output)> DeployAsync(params string[] arguments) => DeployAsync(_adb, arguments);

    private Task<(int ExitCode, string Output)> DeployAsync(IProcessProvider processes, params string[] arguments) =>
        ToolRunner.RunAsync([], ClientPatches.ByVersion, ServerDataSources.ByVersion, processes, new StubWebProvider(_ => true),
            ["deploy", "--settings", Path.Combine(_directory.Path, ".env"), .. arguments]);
}
