using System.Globalization;
using System.IO.Compression;
using Gareth.Tools.Commands;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Commands;

public sealed class BackupCommandTests : IDisposable
{
    private const string BasePath = "/data/app/~~a==/game-b==/base.apk";
    private const string SplitPath = "/data/app/~~a==/game-b==/split_config.en.apk";

    private readonly TemporaryDirectory _directory = new();
    private readonly string _output;
    private readonly Dictionary<string, byte[]> _data = SyntheticOriginals.DeviceDataEntries();
    private readonly byte[] _original = SyntheticApk.Create(SyntheticOriginals.ApkEntries());
    private readonly StubProcessProvider _adb;
    private byte[] _apk;
    private string _devices = "PHONE1\tdevice";
    private string _paths = $"package:{BasePath}\n";
    private DateTimeOffset _modified = new(2023, 5, 12, 8, 30, 0, TimeSpan.Zero);
    private int _filesNotSent;
    private int _bytesNotSent;
    private int _tarBytesNotSent;
    private bool _isStopped;
    private ProcessResult _stream = new(0, string.Empty);

    public BackupCommandTests()
    {
        _output = Path.Combine(_directory.Path, "originals");
        _apk = _original;
        _adb = new StubProcessProvider(Respond, Send);
    }

    [Fact(DisplayName = "Backup should save the APK and every data file, and check them, when the phone has the original game")]
    public async Task Test1()
    {
        When("I back up the game");
        var (exitCode, output) = await BackupAsync();

        Then("I expect the APK and a zip with every file, and nothing else");
        exitCode.Should().Be(0, output);
        Directory.GetFiles(_output).Select(Path.GetFileName).Should().BeEquivalentTo(BackupCommand.ApkName, BackupCommand.DeviceDataName);
        (await File.ReadAllBytesAsync(Path.Combine(_output, BackupCommand.ApkName), TestContext.Current.CancellationToken)).Should().Equal(_original);
        ReadZip().Should().BeEquivalentTo(_data.ToDictionary(file => $"{KnownApks.Package}/{file.Key}", file => file.Value));

        Then("I expect them to be checked, and what to do next");
        output.Should().Contain("  4 of 4 files")
            .And.Contain("Found the APK and a complete device data backup for 9.9.9 (1).")
            .And.Contain("Copy both files to another drive or computer as well")
            .And.Contain("The game's private data is not in the backup");
    }

    [Fact(DisplayName = "Backup should only read from the phone")]
    public async Task Test2()
    {
        When("I back up the game");
        await BackupAsync();

        Then("I expect only commands that read");
        _adb.Commands.Should().Equal(
            "adb devices",
            $"adb -s PHONE1 shell pm path {KnownApks.Package}",
            $"adb -s PHONE1 shell find /sdcard/Android/data/{KnownApks.Package} -type f 2>/dev/null | wc -l",
            $"adb -s PHONE1 shell stat -c %s '{BasePath}'",
            $"adb -s PHONE1 exec-out cat '{BasePath}'",
            $"adb -s PHONE1 exec-out tar -c -C /sdcard/Android/data {KnownApks.Package} 2>/dev/null");
    }

    [Theory(DisplayName = "Backup should keep the time of each file when it was changed in ")]
    [InlineData(2023, 2023)]
    [InlineData(1970, 1980)]
    public async Task Test3(int modified, int expected)
    {
        Given("files from that year, which a zip can only hold from 1980 on");
        _modified = new DateTimeOffset(modified, 5, 12, 8, 30, 0, TimeSpan.Zero);

        When("I back up the game");
        await BackupAsync();

        Then("I expect that year, or the first one a zip can hold");
        using var zip = ZipFile.OpenRead(Path.Combine(_output, BackupCommand.DeviceDataName));
        zip.Entries.Should().OnlyContain(entry => entry.LastWriteTime.Year == expected);
    }

    [Fact(DisplayName = "Backup should keep the copy but fail and warn when the phone has another APK")]
    public async Task Test4()
    {
        Given("a phone with a patched game");
        _apk = SyntheticApk.Create(SyntheticOriginals.ApkEntries(SyntheticOriginals.Table()[..^1]));

        When("I back up the game");
        var (exitCode, output) = await BackupAsync();

        Then("I expect both files, and a warning that they are not the original game");
        exitCode.Should().Be(1);
        Directory.GetFiles(_output).Should().HaveCount(2);
        output.Should().Contain("WARNING: everything the phone has was copied, but it is not the complete original game.")
            .And.Contain("If the phone has a copy that Gareth patched, its APK can't replace the original one.")
            .And.NotContain("The game is backed up.");
    }

    [Fact(DisplayName = "Backup should save every part when the game was installed in parts")]
    public async Task Test5()
    {
        Given("a game in two parts");
        _paths += $"package:{SplitPath}\n";

        When("I back up the game");
        await BackupAsync();

        Then("I expect both parts and the data");
        Directory.GetFiles(_output).Select(Path.GetFileName).Should()
            .BeEquivalentTo(BackupCommand.ApkName, "echoes-of-mana-split_config.en.apk", BackupCommand.DeviceDataName);
    }

    [Fact(DisplayName = "Backup should copy nothing when the folder already has files")]
    public async Task Test6()
    {
        Given("a folder with an earlier backup");
        Directory.CreateDirectory(_output);
        var earlier = Path.Combine(_output, BackupCommand.DeviceDataName);
        await File.WriteAllTextAsync(earlier, "years of memories", TestContext.Current.CancellationToken);

        When("I back up the game there");
        var (exitCode, output) = await BackupAsync();

        Then("I expect it to fail without touching the phone or the earlier backup");
        exitCode.Should().Be(1);
        output.Should().Contain("already has files, such as device-data.zip.").And.Contain("Choose another folder with --output.");
        _adb.Commands.Should().BeEmpty();
        (await File.ReadAllTextAsync(earlier, TestContext.Current.CancellationToken)).Should().Be("years of memories");
    }

    [Theory(DisplayName = "Backup should fail, say the game is not backed up and leave no files when ")]
    [InlineData("the game is not installed", "does not have the game")]
    [InlineData("the game has no data", "none of its downloaded data")]
    [InlineData("the APK is cut short", "of the APK's")]
    [InlineData("a data file does not arrive", "The phone has 4 files, but 3 arrived.")]
    [InlineData("the data is cut short", "The phone stopped sending in the middle of a file.")]
    [InlineData("it is stopped halfway", "The operation was canceled.")]
    [InlineData("adb fails", "The phone stopped sending: error: closed")]
    public async Task Test7(string problem, string expected)
    {
        Given("that problem");
        _paths = problem == "the game is not installed" ? string.Empty : _paths;
        _bytesNotSent = problem == "the APK is cut short" ? 1 : 0;
        _filesNotSent = problem == "a data file does not arrive" ? 1 : 0;
        _tarBytesNotSent = problem == "the data is cut short" ? 2000 : 0;
        _isStopped = problem == "it is stopped halfway";
        _stream = problem == "adb fails" ? new ProcessResult(1, "error: closed\n") : _stream;
        if (problem == "the game has no data")
        {
            _data.Clear();
        }

        When("I back up the game");
        var (exitCode, output) = await BackupAsync();

        Then("I expect it to fail, say why and keep nothing that looks like a backup");
        exitCode.Should().Be(1);
        output.Should().Contain(expected).And.Contain("The game was NOT backed up.");
        (Directory.Exists(_output) ? Directory.GetFiles(_output) : []).Should().BeEmpty();
    }

    [Fact(DisplayName = "Backup should say what to do when no phone is connected")]
    public async Task Test8()
    {
        Given("no phone");
        _devices = string.Empty;

        When("I back up the game");
        var (exitCode, output) = await BackupAsync();

        Then("I expect it to fail and say how to connect one");
        exitCode.Should().Be(1);
        output.Should().Contain("No phone is connected.");
    }

    [Fact(DisplayName = "Backup should say where to get adb when it is not installed")]
    public async Task Test9()
    {
        Given("a computer without adb");
        var processes = new StubProcessProvider(_ => throw new ProgramNotFoundException("adb", new FileNotFoundException()));

        When("I back up the game");
        var (exitCode, output) = await BackupAsync(processes);

        Then("I expect it to say where to get it");
        exitCode.Should().Be(1);
        output.Should().Contain("adb was not found. Install Platform Tools from ");
    }

    public void Dispose() => _directory.Dispose();

    private ProcessResult Respond(string command) => command switch
    {
        "adb devices" => new ProcessResult(0, $"List of devices attached\n{_devices}\n"),
        _ when command.Contains(" pm path ", StringComparison.Ordinal) => new ProcessResult(_paths.Length == 0 ? 1 : 0, _paths),
        _ when command.Contains(" find ", StringComparison.Ordinal) => Number(_data.Count),
        _ when command.Contains(" stat ", StringComparison.Ordinal) => Number(_apk.Length),
        _ => _stream,
    };

    private byte[] Send(string command) => command.Contains(" cat ", StringComparison.Ordinal)
        ? _apk[..^_bytesNotSent]
        : _isStopped ? throw new OperationCanceledException()
        : TestTar.Create(KnownApks.Package, _data.Skip(_filesNotSent).ToDictionary(), _modified) is var tar && _tarBytesNotSent > 0
            ? tar[..^_tarBytesNotSent]
            : tar;

    private static ProcessResult Number(int number) => new(0, number.ToString(CultureInfo.InvariantCulture) + "\n");

    private Dictionary<string, byte[]> ReadZip()
    {
        using var zip = ZipFile.OpenRead(Path.Combine(_output, BackupCommand.DeviceDataName));
        return zip.Entries.ToDictionary(entry => entry.FullName, entry =>
        {
            using var contents = new MemoryStream();
            using var stream = entry.Open();
            stream.CopyTo(contents);
            return contents.ToArray();
        });
    }

    private Task<(int ExitCode, string Output)> BackupAsync() => BackupAsync(_adb);

    private Task<(int ExitCode, string Output)> BackupAsync(IProcessProvider processes) =>
        ToolRunner.RunAsync(
            [KnownApkFactory.For(SyntheticApk.Version, "game_9.9.9-1.apk", _original)],
            ClientPatches.ByVersion,
            SyntheticOriginals.Sources,
            processes,
            new StubWebProvider(_ => true),
            "backup",
            "--output",
            _output);
}
