using Gareth.Tools.Database;
using Gareth.Tools.Originals;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Commands;

public sealed class RestoreCommandTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly string _settings;
    private readonly string _compose;
    private readonly string _archive;
    private Func<string, ProcessResult> _respond = _ => new ProcessResult(0, string.Empty);
    private readonly StubProcessProvider _docker;

    public RestoreCommandTests()
    {
        _settings = Path.Combine(_directory.Path, ".env");
        _compose = $"docker compose --project-directory {_directory.Path} --file {Path.Combine(_directory.Path, "compose.yaml")}";
        _archive = Path.Combine(_directory.Path, "backups", "gareth-20261201-080000.archive.gz");
        Directory.CreateDirectory(Path.GetDirectoryName(_archive)!);
        File.WriteAllBytes(_archive, [0x1f, 0x8b]);
        _docker = new StubProcessProvider(command => _respond(command), _ => [0x1f, 0x8b, 0x01]);
    }

    [Fact(DisplayName = "Restore should only say what it would do when not given --yes")]
    public async Task Test1()
    {
        When("I restore without --yes");
        var (exitCode, output) = await RestoreAsync(_archive);

        Then("I expect it to say what it would replace, and run nothing");
        exitCode.Should().Be(1);
        output.Should().Contain($"This replaces every player on the server with the ones in {_archive}").And.Contain("--yes");
        _docker.Commands.Should().BeEmpty();
    }

    [Fact(DisplayName = "Restore should dump the players first, then stop the server, load the dump and start the server again")]
    public async Task Test2()
    {
        When("I restore with --yes");
        var (exitCode, output) = await RestoreAsync(_archive, "--yes");

        Then("I expect the steps in order");
        exitCode.Should().Be(0, output);
        _docker.Commands.Should().Equal(
            $"{_compose} exec -T mongodb sh -c {ServerDatabase.DumpScript}",
            $"{_compose} stop server",
            $"{_compose} cp {_archive} mongodb:{ServerDatabase.RestoreFileInContainer}",
            $"{_compose} exec -T mongodb sh -c {ServerDatabase.RestoreScript}",
            $"{_compose} start server");
        ServerDatabase.RestoreScript.Should().Contain("--drop").And.Contain("--nsInclude='gareth.*'").And.Contain($"rm -f {ServerDatabase.RestoreFileInContainer}");

        Then("I expect the server's own game date gone before the load, so a dump from before game dates shows today");
        ServerDatabase.RestoreScript.Should().StartWith("mongosh").And.Contain("""db.settings.deleteOne({ _id: 'calendar' })" && mongorestore""");

        Then("I expect the players it replaced kept, and say so");
        var before = Path.Combine(_directory.Path, "backups", "gareth-before-restore-20261214-120000.archive.gz");
        File.Exists(before).Should().BeTrue();
        output.Should().Contain($"Saved the players it replaces to {before}").And.Contain("The server is starting again.");
    }

    [Fact(DisplayName = "Restore should start the server again and fail when the database cannot load the dump")]
    public async Task Test3()
    {
        Given("a database that cannot load the dump");
        _respond = command => command.Contains("mongorestore", StringComparison.Ordinal) ? new ProcessResult(1, "bad archive") : new ProcessResult(0, string.Empty);

        When("I restore with --yes");
        var (exitCode, output) = await RestoreAsync(_archive, "--yes");

        Then("I expect it to fail and say so, with the server started again");
        exitCode.Should().Be(1);
        output.Should().Contain("The database could not load the dump.");
        _docker.Commands[^1].Should().Be($"{_compose} start server");
    }

    [Fact(DisplayName = "Restore should stop before changing anything when the dump of the current players fails")]
    public async Task Test4()
    {
        Given("a database that cannot be dumped");
        _respond = command => command.Contains("mongodump", StringComparison.Ordinal) ? new ProcessResult(1, "not running") : new ProcessResult(0, string.Empty);

        When("I restore with --yes");
        var (exitCode, _) = await RestoreAsync(_archive, "--yes");

        Then("I expect it to fail with the server left alone");
        exitCode.Should().Be(1);
        _docker.Commands.Should().ContainSingle();
    }

    [Fact(DisplayName = "Restore should fail and say so when there is no dump at the path")]
    public async Task Test5()
    {
        When("I restore a file that is not there");
        var missing = Path.Combine(_directory.Path, "missing.archive.gz");
        var (exitCode, output) = await RestoreAsync(missing, "--yes");

        Then("I expect it to fail and run nothing");
        exitCode.Should().Be(1);
        output.Should().Contain($"There is no dump at {missing}.");
        _docker.Commands.Should().BeEmpty();
    }

    public void Dispose() => _directory.Dispose();

    private Task<(int ExitCode, string Output)> RestoreAsync(params string[] arguments) =>
        ToolRunner.RunAsync(
            Array.Empty<KnownApk>(), Gareth.Tools.Patching.ClientPatches.ByVersion, Gareth.Tools.Preparing.ServerDataSources.ByVersion,
            _docker, new StubWebProvider(_ => true), ["restore", "--settings", _settings, .. arguments]);
}
