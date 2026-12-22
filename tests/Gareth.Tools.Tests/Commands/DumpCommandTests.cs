using Gareth.Tools.Database;
using Gareth.Tools.Originals;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Commands;

public sealed class DumpCommandTests : IDisposable
{
    private static readonly byte[] Archive = [0x1f, 0x8b, 0x08, 0x00, 0x2a];

    private readonly TemporaryDirectory _directory = new();
    private readonly string _settings;
    private readonly string _compose;
    private ProcessResult _result = new(0, string.Empty);
    private readonly StubProcessProvider _docker;

    public DumpCommandTests()
    {
        _settings = Path.Combine(_directory.Path, ".env");
        _compose = $"docker compose --project-directory {_directory.Path} --file {Path.Combine(_directory.Path, "compose.yaml")}";
        _docker = new StubProcessProvider(_ => _result, _ => Archive);
    }

    [Fact(DisplayName = "Dump should save the database's archive to the backups folder, named for the time")]
    public async Task Test1()
    {
        When("I dump the database");
        var (exitCode, output) = await DumpAsync();

        Then("I expect the archive mongodump streamed, in backups, and no partial file left");
        exitCode.Should().Be(0, output);
        var path = Path.Combine(_directory.Path, "backups", "gareth-20261214-120000.archive.gz");
        (await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken)).Should().Equal(Archive);
        Directory.GetFiles(Path.Combine(_directory.Path, "backups")).Should().ContainSingle();
        output.Should().Contain($"Saved the players to {path}");

        Then("I expect mongodump run in the database container, leaving out the remembered requests");
        _docker.Commands.Should().Equal($"{_compose} exec -T mongodb sh -c {ServerDatabase.DumpScript}");
        ServerDatabase.DumpScript.Should().Contain("--archive --gzip").And.Contain("--excludeCollection=receivedRequests");
    }

    [Fact(DisplayName = "Dump should write to the file --output names")]
    public async Task Test2()
    {
        When("I dump to a file of my own");
        var path = Path.Combine(_directory.Path, "elsewhere", "players.archive.gz");
        var (exitCode, output) = await DumpAsync("--output", path);

        Then("I expect the archive there");
        exitCode.Should().Be(0, output);
        (await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken)).Should().Equal(Archive);
    }

    [Fact(DisplayName = "Dump should fail, say why and keep no file when the database does not answer")]
    public async Task Test3()
    {
        Given("a database that is not running");
        _result = new ProcessResult(1, "service \"mongodb\" is not running");

        When("I dump the database");
        var (exitCode, output) = await DumpAsync();

        Then("I expect it to fail with Docker's message and what to do, and no file");
        exitCode.Should().Be(1);
        output.Should().Contain("service \"mongodb\" is not running").And.Contain("The database could not be dumped. Is the server running?");
        Directory.Exists(Path.Combine(_directory.Path, "backups")).Should().BeTrue();
        Directory.GetFiles(Path.Combine(_directory.Path, "backups")).Should().BeEmpty();
    }

    public void Dispose() => _directory.Dispose();

    private Task<(int ExitCode, string Output)> DumpAsync(params string[] arguments) =>
        ToolRunner.RunAsync(
            Array.Empty<KnownApk>(), Gareth.Tools.Patching.ClientPatches.ByVersion, Gareth.Tools.Preparing.ServerDataSources.ByVersion,
            _docker, new StubWebProvider(_ => true), ["dump", "--settings", _settings, .. arguments]);
}
