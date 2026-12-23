using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Tests.Settings;

public sealed class ServerSettingsTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();

    [Fact(DisplayName = "Server settings should keep every other line when one value changes")]
    public async Task Test1()
    {
        Given("a file with a comment, a value of the operator's own and an address");
        var path = _directory.Write(".env", "# my server\nGARETH_VERSION=0.1.0\nGARETH_ADDRESS=http://old:1\n");
        var settings = await LoadAsync(path);

        When("I change the address, add a port and save");
        settings[ServerSettings.Address] = "http://new:2";
        settings[ServerSettings.Port] = "2";
        await settings.SaveAsync(TestContext.Current.CancellationToken);

        Then("I expect only those lines to differ");
        (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken))
            .Should().Be("# my server\nGARETH_VERSION=0.1.0\nGARETH_ADDRESS=http://new:2\nGARETH_PORT=2\n");
    }

    [Theory(DisplayName = "Server settings should give back the same value after saving when it is ")]
    [InlineData("plain", "http://10.0.0.2:8900")]
    [InlineData("a path with spaces", "/home/me/my game.apk")]
    [InlineData("a Windows path with a quote and a dollar sign", "C:\\it's $mine\\game.apk")]
    public async Task Test2(string _, string value)
    {
        Given("a value saved where there was no settings file yet");
        var path = Path.Combine(_directory.Path, ".env");
        var settings = await LoadAsync(path);
        settings[ServerSettings.Apk] = value;
        await settings.SaveAsync(TestContext.Current.CancellationToken);

        When("I load the settings again");
        var loaded = await LoadAsync(path);

        Then("I expect the same value");
        loaded[ServerSettings.Apk].Should().Be(value);
    }

    [Theory(DisplayName = "Server settings should read a value the operator wrote when it is ")]
    [InlineData("in double quotes", "GARETH_DATA=\"./my data\"", "./my data")]
    [InlineData("spaced out", "  GARETH_DATA = ./data ", "./data")]
    [InlineData("empty", "GARETH_DATA=", null)]
    [InlineData("for a longer name", "GARETH_DATABASE_PORT=1", null)]
    public async Task Test3(string _, string line, string? expected)
    {
        Given("a file with that line");
        var path = _directory.Write(".env", line);

        When("I load it");
        var settings = await LoadAsync(path);

        Then("I expect its value");
        settings[ServerSettings.Data].Should().Be(expected);
    }

    public void Dispose() => _directory.Dispose();

    private static Task<ServerSettings> LoadAsync(string path) =>
        ServerSettings.LoadAsync(new FileSystemProvider(), path, TestContext.Current.CancellationToken);
}
