using System.Text.Json;
using Gareth.Testing;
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
        FilesIn("master").Should().BeEquivalentTo(["MasterThing.json", "layouts.txt"]);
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
    [InlineData("APK", "game.apk", "There is no APK in {0}. Run verify to see which one Gareth is built for.")]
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

    [Fact(DisplayName = "Prepare should warn and leave out what is missing when the backup is missing a bundle in the catalog")]
    public async Task Test7()
    {
        Given("a backup without one of the bundles");
        var deviceData = SyntheticOriginals.DeviceDataEntries();
        deviceData.Remove(SyntheticOriginals.CachedBundleEntry);
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), deviceData);

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect it to warn, name the missing file and write the rest");
        exitCode.Should().Be(0, output);
        output.Should().Contain("WARNING: The device data backup is not complete. It has 1 missing and 0 damaged files, such as cccc/one.bundle.");
        FilesIn("cdn").Should().BeEquivalentTo([Path.Combine("Android", "dddd", "eeee.bundle")]);
        FilesIn("master").Should().NotBeEmpty();
    }

    [Fact(DisplayName = "Prepare should fail and write nothing when the backup's catalog is cut short, since nothing else can be found without it")]
    public async Task Test11()
    {
        Given("a backup whose catalog is cut short");
        var deviceData = SyntheticOriginals.DeviceDataEntries();
        deviceData[SyntheticOriginals.CatalogEntry] = deviceData[SyntheticOriginals.CatalogEntry][..^1];
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), deviceData);

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect it to fail, say why and write nothing");
        exitCode.Should().Be(1);
        output.Should().Contain("The device data backup has nothing to use: its list of the game's files is damaged.");
        Directory.Exists(_output).Should().BeFalse();
    }

    [Fact(DisplayName = "Prepare should warn and carry on when the APK is not the one Gareth is built for")]
    public async Task Test12()
    {
        Given("an APK Gareth does not know, whose files are where it expects them");
        var deviceData = SyntheticOriginals.DeviceDataEntries();
        WriteOriginals(SyntheticOriginals.ApkEntries(), deviceData);

        When("I prepare");
        var (exitCode, output) = await PrepareAsync([KnownApkFactory.For(SyntheticApk.Version, "other.apk", [1, 2, 3])], SyntheticOriginals.Sources);

        Then("I expect a warning that names both, and everything to be written");
        exitCode.Should().Be(0, output);
        output.Should().Contain("WARNING: game.apk is not the APK Gareth is built for, the Google Play release of 9.9.9 (1).")
            .And.Contain("Carrying on anyway. This is not supported");
        FilesIn("assetpacks").Should().HaveCount(2);
        FilesIn("master").Should().BeEquivalentTo(["MasterThing.json", "layouts.txt"]);
        FilesIn("cdn").Should().HaveCount(2);
    }

    [Fact(DisplayName = "Prepare should warn, carry on and give the backup's own catalog setting when the backup is from another version or language")]
    public async Task Test13()
    {
        Given("a backup in another language, which has its own catalog");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.OtherLanguageDeviceDataEntries());

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect a warning, and that catalog and its bundle to be served");
        exitCode.Should().Be(0, output);
        output.Should().Contain("WARNING: The device data backup is not the data Gareth is built for, which is the last update of 9.9.9 (1) in English.")
            .And.Contain("The server's Game:CatalogHash setting must be ffff.")
            .And.Contain("With Docker, put GARETH_CATALOG_HASH=ffff in .env.");
        FilesIn("cdn").Should().BeEquivalentTo([Path.Combine("Android", "ffff", "abab.bundle"), Path.Combine("Android", "cccc", "one.bundle")]);
    }

    [Fact(DisplayName = "Prepare should prefer the backup Gareth is built for when the folder has others too")]
    public async Task Test14()
    {
        Given("the expected backup between two in another language");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.DeviceDataEntries());
        var other = SyntheticApk.Create(SyntheticOriginals.OtherLanguageDeviceDataEntries());
        foreach (var name in new[] { "a.zip", "b.zip", "z.zip" })
        {
            await File.WriteAllBytesAsync(Path.Combine(_originals, name), other, TestContext.Current.CancellationToken);
        }

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.Sources);

        Then("I expect the expected backup to be used, without a warning");
        exitCode.Should().Be(0, output);
        output.Should().Contain("setting must be dddd.").And.NotContain("WARNING");
    }

    [Fact(DisplayName = "Prepare should fail and point to the warning when an APK Gareth is not built for does not have what it needs")]
    public async Task Test15()
    {
        Given("an APK Gareth does not know, without the master data");
        WriteOriginals(new Dictionary<string, byte[]> { [ClientPatches.MetadataEntry] = new byte[200] }, SyntheticOriginals.DeviceDataEntries());

        When("I prepare");
        var (exitCode, output) = await PrepareAsync([KnownApkFactory.For(SyntheticApk.Version, "other.apk", [1, 2, 3])], SyntheticOriginals.Sources);

        Then("I expect it to fail, say what is missing and that the warning explains it");
        exitCode.Should().Be(1);
        output.Should().Contain("The archive has no entry assets/assetpack/aaaa/master.bundle.").And.Contain("The warning above is the likely reason.");
    }

    [Fact(DisplayName = "Prepare should ask which APK to try when there are several and none is the one Gareth is built for")]
    public async Task Test16()
    {
        Given("two APKs Gareth does not know");
        WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.DeviceDataEntries());
        File.Copy(Path.Combine(_originals, "game.apk"), Path.Combine(_originals, "game2.apk"));

        When("I prepare");
        var (exitCode, output) = await PrepareAsync([KnownApkFactory.For(SyntheticApk.Version, "other.apk", [1, 2, 3])], SyntheticOriginals.Sources);

        Then("I expect it to fail and say how to choose");
        exitCode.Should().Be(1);
        output.Should().Contain("none is the one Gareth is built for. Choose one to try with --apk.");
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

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Prepare should find every real asset pack, table and bundle when the originals are in data/originals")]
    public async Task Test8()
    {
        Given("the real originals, if this machine has them");
        var originals = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "originals"));
        GameData.Require(Directory.Exists(originals), $"The originals are not in {originals}.");
        var files = new FileSystemProvider();
        var cancellationToken = TestContext.Current.CancellationToken;
        var original = await new ApkFinder(files, KnownApks.All).FindAsync(null, originals, cancellationToken);
        await using var apkStream = files.OpenRead(original.Path);
        var apk = new ZipReader(apkStream);
        using var backup = DeviceDataBackup.Find(files, null, originals, ServerDataSources.Version1131);
        var builder = new ServerDataBuilder(files, _output);

        When("I extract the asset packs and tables, and check the backup without copying its 6.5 GB");
        var packs = builder.ExtractAssetPacks(apk, cancellationToken);
        var check = backup.Check(apk);
        var gameText = check.Files.Where(file => file.DownloadPath.StartsWith(ServerDataSources.Version1131.GameTextFolder, StringComparison.Ordinal)).ToList();
        builder.CopyCdn(gameText, cancellationToken);
        var tables = builder.ExtractMasterData(apk, ServerDataSources.Version1131, cancellationToken);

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
            ["MasterEquipment"] = 57,
            ["MasterEquipmentMainOption"] = 21,
            ["MasterEquipmentSubOption"] = 72,
            ["MasterEquipmentSubOptionRate"] = 12,
            ["MasterLotteryEquipmentSeries"] = 19,
            ["MasterEquipmentLevel"] = 20,
            ["MasterEquipmentExpItem"] = 3,
            ["MasterBattleItem"] = 5,
            ["MasterBoostItem"] = 2,
            ["MasterCharacterAwakeItem"] = 1,
            ["MasterCharacterExpItem"] = 3,
            ["MasterManaBoardItem"] = 25,
            ["MasterMemoryGemExpItem"] = 3,
            ["MasterCharacterSellPrice"] = 6,
            ["MasterSellItemLottery"] = 15,
            ["MasterMission"] = 1606,
            ["MasterMissionAchievement"] = 3,
            ["MasterBingoMissionSheet"] = 62,
            ["MasterBingoMissionCell"] = 558,
            ["MasterFixedEquipment"] = 15,
            ["MasterFixedEquipmentSubOption"] = 60,
            ["MasterMemoryGem"] = 126,
            ["MasterMemoryGemLevel"] = 61,
            ["MasterMemoryGemLimitBreak"] = 15,
            ["MasterMemoryGemSellPrice"] = 3,
            ["MasterQuestEpisode"] = 82,
            ["MasterQuestCampaign"] = 83,
            ["MasterQuestBonus"] = 84,
            ["MasterStaminaProduct"] = 20,
            ["MasterStaminaItem"] = 4,
            ["MasterEquipmentReset"] = 18,
            ["MasterEquipmentSellPrice"] = 6,
            ["MasterDefineValue"] = 95,
            ["MasterTutorial"] = 71,
            ["MasterManaBoard"] = 6,
            ["MasterManaBoardPanel"] = 588,
            ["MasterTreasureChest"] = 60,
            ["MasterQuestDrop"] = 2235,
            ["MasterLoginBonusContent"] = 400,
            ["MasterLotteryStep"] = 132,
            ["MasterLotteryPointItem"] = 38,
            ["MasterExchangeItem"] = 836,
            ["MasterRelease"] = 805,
            ["MasterLoginBonus"] = 59,
            ["MasterCharacterLevel"] = 200,
            ["MasterStatusWaterItem"] = 7,
            ["MasterCharacterStatusWaterLimit"] = 5,
            ["MasterUserLevel"] = 300,
            ["MasterQuestMission"] = 48,
            ["MasterQuestTimeRank"] = 22,
            ["MasterWeapon"] = 104,
            ["MasterRewardTowerClear"] = 20,
            ["MasterAbyss"] = 1,
            ["MasterRewardAbyssClear"] = 10,
            ["MasterAbyssProduct"] = 5,
            ["MasterEvent"] = 9,
            ["MasterEventRankingScore"] = 45,
            ["MasterEventRankingReward"] = 99,
            ["MasterUserLinkLevel"] = 980,
            ["MasterUserWeaponLevel"] = 1320,
            ["MasterCharacterStatus"] = 102,
            ["MasterCharacterAwakingStatus"] = 102,
            ["MasterMemoryGemStatus"] = 125,
            ["MasterMemoryGemRarityStatus"] = 21,
            ["MasterEquipmentMainOptionEffect"] = 65,
            ["MasterEquipmentMainOptionStatus"] = 260,
            ["MasterEquipmentSeries"] = 19,
            ["MasterInvite"] = 1,
            ["MasterInviteCondition"] = 4,
            ["L10NCharacter"] = 161,
            ["L10NIdentity"] = 177,
            ["L10NMemoryGem"] = 252,
            ["L10NLotteryShop"] = 282,
        });
        check.IsComplete.Should().BeTrue(check.Describe());
        check.Files.Should().HaveCount(9985).And.OnlyHaveUniqueItems(file => file.DownloadPath);

        Then("I expect the first chapter's values, including one after a gap in the columns");
        var chapters = JsonElement.Parse(await ReadAsync("master", "MasterQuestChapter.json"));
        chapters[0].GetProperty("MasterQuestChapterId").GetInt64().Should().Be(210010000101);
        chapters[0].GetProperty("ClearMasterRewardGroupId").GetInt64().Should().Be(420013000001);
    }

    [Fact(DisplayName = "Prepare should write the game's English names from the bundle in the device data")]
    public async Task Test17()
    {
        Given("a backup whose cached bundle has a table of names");
        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), SyntheticOriginals.DeviceDataEntriesWithGameText());

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.SourcesWithGameText);

        Then("I expect the names as JSON, and nothing said to be missing");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  master      L10NThing: 1 rows").And.NotContain("English names were not found");
        var names = JsonElement.Parse(await ReadAsync("master", "L10NThing.json"));
        JsonElement.DeepEquals(names, JsonElement.Parse("""[{"Id":7,"Text":"Ally of Mana"}]""")).Should().BeTrue(names.ToString());
    }

    [Theory(DisplayName = "Prepare should write no names, say so and carry on when the device data has ")]
    [InlineData("the bundle without the names in it", false)]
    [InlineData("no such bundle", true)]
    public async Task Test18(string _, bool isBundleMissing)
    {
        Given("a backup without the game's names");
        var deviceData = SyntheticOriginals.DeviceDataEntries();
        if (isBundleMissing)
        {
            deviceData.Remove(SyntheticOriginals.CachedBundleEntry);
        }

        var knownApks = WriteOriginals(SyntheticOriginals.ApkEntries(), deviceData);

        When("I prepare");
        var (exitCode, output) = await PrepareAsync(knownApks, SyntheticOriginals.SourcesWithGameText);

        Then("I expect an empty table, a note about it, and the other tables written");
        exitCode.Should().Be(0, output);
        output.Should().Contain("The game's English names were not found in the device data, so the dashboard shows ids instead of some names. The game is not affected.");
        (await ReadAsync("master", "L10NThing.json")).Should().Equal("[]"u8.ToArray());
        FilesIn("master").Should().BeEquivalentTo(["MasterThing.json", "L10NThing.json", "layouts.txt"]);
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
