using Gareth.Tools.Originals;

namespace Gareth.Tools.Tests.Commands;

public sealed class VerifyCommandTests : IDisposable
{
    private const string ApkContents = "an apk";
    private const string DeviceDataContents = "a device data backup";

    private readonly TemporaryDirectory _originals = new();

    private readonly KnownOriginal[] _knownOriginals =
    [
        KnownOriginalFactory.For(OriginalKind.Apk, "1.0 (1)", "game_1.0-1.apk", ApkContents),
        KnownOriginalFactory.For(OriginalKind.DeviceData, "1.0 (1)", "game_1.0-1_device-data.zip", DeviceDataContents),
    ];

    [Fact(DisplayName = "Verify should succeed and name the version when the folder has an APK and device data of one version")]
    public async Task Test1()
    {
        Given("a folder with the APK and the device data backup under their usual names");
        _originals.Write("game_1.0-1.apk", ApkContents);
        _originals.Write("game_1.0-1_device-data.zip", DeviceDataContents);

        When("I verify the folder");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, "verify", "--originals", _originals.Path);

        Then("I expect it to succeed");
        exitCode.Should().Be(0);

        Then("I expect each file and the version to be named");
        output.Should().Contain("  APK          game_1.0-1.apk: 1.0 (1)")
            .And.Contain("  device data  game_1.0-1_device-data.zip: 1.0 (1)")
            .And.Contain("Found the APK and device data backup for 1.0 (1).");
    }

    [Fact(DisplayName = "Verify should recognize a file by its contents and give its usual name when the file is named differently")]
    public async Task Test2()
    {
        Given("a folder with both originals, the APK under another name");
        _originals.Write("my-download.apk", ApkContents);
        _originals.Write("game_1.0-1_device-data.zip", DeviceDataContents);

        When("I verify the folder");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, "verify", "--originals", _originals.Path);

        Then("I expect it to succeed, and to say what the APK is usually named");
        exitCode.Should().Be(0);
        output.Should().Contain("  APK          my-download.apk: 1.0 (1), usually named game_1.0-1.apk");
    }

    [Theory(DisplayName = "Verify should fail and list the supported originals when the folder ")]
    [InlineData("has only the APK", "game_1.0-1.apk", ApkContents)]
    [InlineData("has a file of the right size with other contents", "game_1.0-1.apk", "an apl")]
    public async Task Test3(string _, string fileName, string contents)
    {
        Given("a folder without a complete pair of originals");
        _originals.Write(fileName, contents);

        When("I verify the folder");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, "verify", "--originals", _originals.Path);

        Then("I expect it to fail");
        exitCode.Should().Be(1);

        Then("I expect it to list every supported original with its SHA-256");
        output.Should().Contain("Not found: an APK and a device data backup of the same supported version.");
        foreach (var original in _knownOriginals)
        {
            output.Should().Contain($"  {original.StandardFileName}  {original.Sha256}");
        }
    }

    [Fact(DisplayName = "Verify should mark a file as unknown when its contents match no supported original")]
    public async Task Test4()
    {
        Given("a folder with both originals and a notes file");
        _originals.Write("game_1.0-1.apk", ApkContents);
        _originals.Write("game_1.0-1_device-data.zip", DeviceDataContents);
        _originals.Write("notes.txt", "where these came from");

        When("I verify the folder");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, "verify", "--originals", _originals.Path);

        Then("I expect it to succeed, with the notes file marked unknown");
        exitCode.Should().Be(0);
        output.Should().Contain("  unknown      notes.txt");
    }

    [Fact(DisplayName = "Verify should fail and say where to put the originals when the folder does not exist")]
    public async Task Test5()
    {
        Given("a folder that does not exist");
        var missing = Path.Combine(_originals.Path, "missing");

        When("I verify it");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, "verify", "--originals", missing);

        Then("I expect it to fail and name the folder");
        exitCode.Should().Be(1);
        output.Should().Contain($"There is no folder {missing}. Put your APK and device data backup there.");
    }

    [Fact(DisplayName = "Verify should recognize an original through a symbolic link when the folder links to it")]
    public async Task Test6()
    {
        Given("a folder that links to originals kept elsewhere");
        using var elsewhere = new TemporaryDirectory();
        File.CreateSymbolicLink(Path.Combine(_originals.Path, "game_1.0-1.apk"), elsewhere.Write("game_1.0-1.apk", ApkContents));
        File.CreateSymbolicLink(
            Path.Combine(_originals.Path, "game_1.0-1_device-data.zip"),
            elsewhere.Write("game_1.0-1_device-data.zip", DeviceDataContents));

        When("I verify the folder");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, "verify", "--originals", _originals.Path);

        Then("I expect the linked files to be recognized");
        exitCode.Should().Be(0);
        output.Should().Contain("Found the APK and device data backup for 1.0 (1).");
    }

    public void Dispose() => _originals.Dispose();
}
