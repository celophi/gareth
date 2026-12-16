using System.Text.Json;
using Gareth.Tools.Android;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Commands;

public sealed class PrepareCommandTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly string _originals;
    private readonly string _output;

    public PrepareCommandTests()
    {
        _originals = Path.Combine(_directory.Path, "originals");
        _output = Path.Combine(_directory.Path, "server");
        Directory.CreateDirectory(_originals);
    }

    [Fact(DisplayName = "Prepare should write the asset packs, the master data and the CDN when both originals are in place")]
    public async Task Test1()
    {
        Given("an APK with two asset packs, and a backup with the catalog, a bundle and other files");
        var apk = SyntheticOriginals.ApkEntries();
        var deviceData = SyntheticOriginals.DeviceDataEntries();
        var knownApks = WriteOriginals(apk, deviceData);

        When("I prepare the server's data");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect it to succeed, say what it wrote and give the catalog setting");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  assetpacks  2 bundles")
            .And.Contain("  master      MasterThing: 2 rows")
            .And.Contain("  cdn         copying 2 files")
            .And.Contain("The server's Game:CatalogHash setting must be dddd.");

        Then("I expect only the asset packs, in their folders, with the APK's bytes");
        FilesIn("assetpacks").Should().BeEquivalentTo([Path.Combine("aaaa", "master.bundle"), Path.Combine("bbbb", "other.bundle")]);
        (await ReadAsync("assetpacks", "bbbb", "other.bundle")).Should().Equal(apk[SyntheticOriginals.OtherBundleEntry]);

        Then("I expect the table as JSON");
        FilesIn("master").Should().BeEquivalentTo(["MasterThing.json"]);
        var json = JsonElement.Parse(await ReadAsync("master", "MasterThing.json"));
        JsonElement.DeepEquals(json, JsonElement.Parse("""[{"Label":"one","Id":1},{"Label":"two","Id":2}]""")).Should().BeTrue(json.ToString());

        Then("I expect the catalog and the cached bundle under their download names, without the bundle the APK has");
        FilesIn("cdn").Should().BeEquivalentTo([Path.Combine("Android", "dddd", "eeee.bundle"), Path.Combine("Android", "cccc", "one.bundle")]);
        (await ReadAsync("cdn", "Android", "dddd", "eeee.bundle")).Should().Equal(deviceData[SyntheticOriginals.CatalogEntry]);
        (await ReadAsync("cdn", "Android", "cccc", "one.bundle")).Should().Equal(deviceData[SyntheticOriginals.CachedBundleEntry]);
    }

    [Fact(DisplayName = "Prepare should copy a CDN file again only when its size is wrong")]
    public async Task Test2()
    {
        Given("prepared data, with one CDN file cut short and another marked by its age");
        var deviceData = SyntheticOriginals.DeviceDataEntries();
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), deviceData);
        await PrepareAsync(knownApks, SyntheticOriginals.Sources);
        var complete = Path.Combine(_output, "cdn", "Android", "dddd", "eeee.bundle");
        var age = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(complete, age);
        await File.WriteAllTextAsync(Path.Combine(_output, "cdn", "Android", "cccc", "one.bundle"), "cut", TestContext.Current.CancellationToken);

        When("I prepare again");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect the short file to be whole again, and the other left alone");
        exitCode.Should().Be(0, output);
        (await ReadAsync("cdn", "Android", "cccc", "one.bundle")).Should().Equal(deviceData[SyntheticOriginals.CachedBundleEntry]);
        File.GetLastWriteTimeUtc(complete).Should().Be(age);
    }

    [Theory(DisplayName = "Prepare should fail and say what it needs when there is no ")]
    [InlineData("supported APK", "game.apk", "There is no supported APK in {0}. Run verify to see the supported versions.")]
    [InlineData("device data backup", "game.zip", "There is no device data backup in {0}. It must be a zip of the game's UnityCache/Shared folder")]
    public async Task Test3(string _, string missing, string expectedMessage)
    {
        Given("a folder without one of the originals");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.DeviceDataEntries());
        File.Delete(Path.Combine(_originals, missing));

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect it to fail, say why and write nothing");
        exitCode.Should().Be(1);
        output.Should().Contain(string.Format(System.Globalization.CultureInfo.InvariantCulture, expectedMessage, _originals));
        Directory.Exists(_output).Should().BeFalse();
    }

    [Fact(DisplayName = "Prepare should fail when it does not support the originals' version")]
    public async Task Test4()
    {
        Given("originals of a version without a data source");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.DeviceDataEntries());

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, []);

        Then("I expect it to fail, name the version and write nothing");
        exitCode.Should().Be(1);
        output.Should().Contain($"Preparing version {SyntheticApk.Version} is not supported.");
        Directory.Exists(_output).Should().BeFalse();
    }

    [Fact(DisplayName = "Prepare should leave no partial file when a table is damaged")]
    public async Task Test5()
    {
        Given("an APK whose table is cut short");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(SyntheticOriginals.Table()[..^2]), SyntheticOriginals.DeviceDataEntries());

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect it to fail, name the table and leave no file for it");
        exitCode.Should().Be(1);
        output.Should().Contain("MasterThing is damaged.");
        FilesIn("master").Should().BeEmpty();
    }

    [Fact(DisplayName = "Prepare should fail when the metadata is too short to hold the password")]
    public async Task Test6()
    {
        Given("an APK with short metadata");
        var apk = SyntheticOriginals.ApkEntries();
        apk[ClientPatches.MetadataEntry] = new byte[SyntheticOriginals.PasswordOffset + ServerDataSource.MasterPasswordLength - 1];
        var knownApks = WriteOriginals(apk, SyntheticOriginals.DeviceDataEntries());

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect it to fail and say why");
        exitCode.Should().Be(1);
        output.Should().Contain("global-metadata.dat is too short to hold the master data password.");
    }

    [Fact(DisplayName = "Prepare should fail and write nothing when the backup is missing a bundle in the catalog")]
    public async Task Test7()
    {
        Given("a backup without one of the bundles");
        var deviceData = SyntheticOriginals.DeviceDataEntries();
        deviceData.Remove(SyntheticOriginals.CachedBundleEntry);
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), deviceData);

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect it to fail, name the missing file and write nothing");
        exitCode.Should().Be(1);
        output.Should().Contain("The device data backup is not complete. It has 1 missing and 0 damaged files, such as cccc/one.bundle.");
        Directory.Exists(_output).Should().BeFalse();
    }

    [Theory(DisplayName = "Prepare should fail when --device-data names ")]
    [InlineData("a file that does not exist", "missing.zip", "There is no file ")]
    [InlineData("a file that is not a backup", "game.apk", " is not a device data backup. It must be a zip of the game's UnityCache/Shared folder")]
    public async Task Test9(string _, string fileName, string expectedMessage)
    {
        Given("both originals");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.DeviceDataEntries());
        var deviceData = Path.Combine(_originals, fileName);

        When("I prepare with that file as the backup");
        var (exitCode, output) = await ToolRunner.RunAsync(
            knownApks, ClientPatches.ByVersion, SyntheticOriginals.Sources, "prepare", "--originals", _originals, "--output", _output, "--device-data", deviceData);

        Then("I expect it to fail and say why");
        exitCode.Should().Be(1);
        output.Should().Contain(expectedMessage).And.Contain(deviceData);
    }

    [Fact(DisplayName = "Prepare should use the backup --device-data names when it is outside the originals folder")]
    public async Task Test10()
    {
        Given("a backup in another folder");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.DeviceDataEntries());
        var deviceData = Path.Combine(_directory.Path, "elsewhere.zip");
        File.Move(Path.Combine(_originals, "game.zip"), deviceData);

        When("I prepare with that file as the backup");
        var (exitCode, output) = await ToolRunner.RunAsync(
            knownApks, ClientPatches.ByVersion, SyntheticOriginals.Sources, "prepare", "--originals", _originals, "--output", _output, "--device-data", deviceData);

        Then("I expect it to succeed");
        exitCode.Should().Be(0, output);
        FilesIn("cdn").Should().HaveCount(2);
    }

    [Fact(DisplayName = "Prepare should find every real asset pack, table and bundle when the originals are in data/originals")]
    public async Task Test8()
    {
        Given("the real originals, if this machine has them");
        var originals = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "originals"));
        Assert.SkipUnless(Directory.Exists(originals), $"The originals are not in {originals}.");
        var files = new FileSystemProvider();
        var cancellationToken = TestContext.Current.CancellationToken;
        var (apkPath, _) = await new ApkFinder(files, KnownApks.All).FindAsync(null, originals, cancellationToken);
        await using var apkStream = files.OpenRead(apkPath);
        var apk = new ZipReader(apkStream);
        using var backup = DeviceDataBackup.Find(files, null, originals, ServerDataSources.Version1131);
        var builder = new ServerDataBuilder(files, _output);

        When("I extract the asset packs and tables, and check the backup without copying its 6.5 GB");
        var packs = builder.ExtractAssetPacks(apk, cancellationToken);
        var tables = builder.ExtractMasterData(apk, ServerDataSources.Version1131, cancellationToken);
        var check = backup.Check(apk);

        Then("I expect every asset pack, every table the server reads, and every bundle in the catalog");
        packs.Should().Be(408);
        tables.Should().BeEquivalentTo(new Dictionary<string, int>
        {
            ["MasterQuestChapter"] = 1011,
            ["MasterCharacter"] = 161,
            ["MasterLottery"] = 152,
            ["MasterLotteryRate"] = 1049,
            ["MasterLotteryReward"] = 12692,
            ["MasterReward"] = 3859,
            ["MasterLotteryEquipment"] = 469,
            ["MasterWeapon"] = 104,
        });
        check.IsComplete.Should().BeTrue(check.Describe());
        check.Files.Should().HaveCount(9985).And.OnlyHaveUniqueItems(file => file.DownloadPath);

        Then("I expect the first chapter's values, including one after a gap in the columns");
        var chapters = JsonElement.Parse(await ReadAsync("master", "MasterQuestChapter.json"));
        chapters[0].GetProperty("MasterQuestChapterId").GetInt64().Should().Be(210010000101);
        chapters[0].GetProperty("ClearMasterRewardGroupId").GetInt64().Should().Be(420013000001);
    }

    public void Dispose() => _directory.Dispose();

    private KnownApk[] WriteOriginals(Dictionary<string, byte[]> apk, Dictionary<string, byte[]> deviceData)
    {
        var contents = SyntheticApk.Create(apk);
        File.WriteAllBytes(Path.Combine(_originals, "game.apk"), contents);
        File.WriteAllBytes(Path.Combine(_originals, "game.zip"), SyntheticApk.Create(deviceData));
        return [KnownApkFactory.For(SyntheticApk.Version, "game.apk", contents)];
    }

    private string[] FilesIn(string folder)
    {
        var path = Path.Combine(_output, folder);
        return Directory.GetFiles(path, "*", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(path, file)).ToArray();
    }

    private Task<byte[]> ReadAsync(params string[] path) =>
        File.ReadAllBytesAsync(Path.Combine([_output, .. path]), TestContext.Current.CancellationToken);

    private Task<(int ExitCode, string Output)> PrepareAsync(KnownApk[] knownApks, Dictionary<string, ServerDataSource> sources) =>
        ToolRunner.RunAsync(knownApks, ClientPatches.ByVersion, sources, "prepare", "--originals", _originals, "--output", _output);
}
