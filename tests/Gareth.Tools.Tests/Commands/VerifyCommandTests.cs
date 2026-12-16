using Gareth.Tools.Originals;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Commands;

public sealed class VerifyCommandTests : IDisposable
{
    private const string ApkName = "game_9.9.9-1.apk";
    private const string CacheOnlyPrefix = "sdcard/files/";

    private readonly TemporaryDirectory _originals = new();
    private readonly byte[] _apk = SyntheticApk.Create(SyntheticOriginals.ApkEntries());
    private readonly Dictionary<string, byte[]> _deviceData = SyntheticOriginals.DeviceDataEntries();

    [Fact(DisplayName = "Verify should succeed and name the version when the folder has the APK and a complete backup")]
    public async Task Test1()
    {
        Given("a folder with the APK and a device data backup");
        Write(ApkName, _apk);
        Write("backup.zip", SyntheticApk.Create(_deviceData));

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect it to succeed, and each file and the version to be named");
        exitCode.Should().Be(0, output);
        output.Should().Contain($"  APK          {ApkName}: 9.9.9 (1)")
            .And.Contain("  device data  backup.zip: 9.9.9 (1), all 2 files")
            .And.Contain("Found the APK and a complete device data backup for 9.9.9 (1).")
            .And.NotContain("usually named");
    }

    [Fact(DisplayName = "Verify should recognize the APK by its contents and give its usual name when it is named differently")]
    public async Task Test2()
    {
        Given("the APK under another name, and a backup");
        Write("my-download.apk", _apk);
        Write("backup.zip", SyntheticApk.Create(_deviceData));

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect it to succeed, and to say what the APK is usually named");
        exitCode.Should().Be(0, output);
        output.Should().Contain($"  APK          my-download.apk: 9.9.9 (1), usually named {ApkName}");
    }

    [Theory(DisplayName = "Verify should accept a backup that holds ")]
    [InlineData("only the cache folder", '/')]
    [InlineData("backslashes in its paths, as some Windows tools write", '\\')]
    public async Task Test3(string _, char separator)
    {
        Given("a zip of the cache folder alone");
        Write(ApkName, _apk);
        Write("cache.zip", SyntheticApk.Create(_deviceData
            .Where(entry => entry.Key.StartsWith(CacheOnlyPrefix, StringComparison.Ordinal))
            .ToDictionary(entry => entry.Key[CacheOnlyPrefix.Length..].Replace('/', separator), entry => entry.Value)));

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect it to succeed");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  device data  cache.zip: 9.9.9 (1), all 2 files");
    }

    [Theory(DisplayName = "Verify should fail and name a file when the backup has ")]
    [InlineData("a bundle missing", SyntheticOriginals.CachedBundleEntry, false, "1 missing and 0 damaged files, such as cccc/one.bundle")]
    [InlineData("a bundle cut short", SyntheticOriginals.CachedBundleEntry, true, "0 missing and 1 damaged files, such as cccc/one.bundle")]
    [InlineData("its catalog cut short", SyntheticOriginals.CatalogEntry, true, "0 missing and 1 damaged files, such as dddd/eeee.bundle")]
    public async Task Test4(string _, string entry, bool cutShort, string expected)
    {
        Given("a backup with one bad file");
        Write(ApkName, _apk);
        var contents = _deviceData[entry];
        _deviceData.Remove(entry);
        if (cutShort)
        {
            _deviceData[entry] = contents[..^1];
        }

        Write("backup.zip", SyntheticApk.Create(_deviceData));

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect it to fail and say what is wrong");
        exitCode.Should().Be(1);
        output.Should().Contain($"  device data  backup.zip: 9.9.9 (1), {expected}")
            .And.Contain("Gareth is built for this APK and a complete device data backup of the same version:");
    }

    [Fact(DisplayName = "Verify should fail when the backup's catalog cannot be read")]
    public async Task Test5()
    {
        Given("a backup whose catalog is a whole bundle without a catalog in it");
        Write(ApkName, _apk);
        _deviceData[SyntheticOriginals.CatalogEntry] = _deviceData[SyntheticOriginals.CachedBundleEntry];
        Write("backup.zip", SyntheticApk.Create(_deviceData));

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect it to fail and say the backup is damaged");
        exitCode.Should().Be(1);
        output.Should().Contain("  device data  backup.zip: 9.9.9 (1), damaged: ");
    }

    [Fact(DisplayName = "Verify should say what it needs when the folder has neither original")]
    public async Task Test6()
    {
        Given("a folder with a file of the APK's size but other contents, and a zip that is not a backup");
        Write(ApkName, [.. _apk[..^1], (byte)(_apk[^1] + 1)]);
        Write("photos.zip", SyntheticApk.Create(new Dictionary<string, byte[]> { ["photo.jpg"] = [1, 2, 3] }));
        _originals.Write("notes.txt", "where these came from");

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect the APK to be named as another one, and the rest to be unknown");
        exitCode.Should().Be(1);
        output.Should().Contain($"  APK          {ApkName}: not the one Gareth is built for").And.Contain("  unknown      photos.zip").And.Contain("  unknown      notes.txt");

        Then("I expect the APK's SHA-256 and what the backup must hold");
        output.Should().Contain($"    SHA-256 {KnownApk().Sha256}").And.Contain("which has dddd_en_eeee.bundle in that folder.");
    }

    [Fact(DisplayName = "Verify should fail without checking the backup when its APK is missing")]
    public async Task Test7()
    {
        Given("a folder with only a backup");
        Write("backup.zip", SyntheticApk.Create(_deviceData));

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect it to fail and say the backup needs its APK to be checked");
        exitCode.Should().Be(1);
        output.Should().Contain("  device data  backup.zip: 9.9.9 (1), not checked without an APK");
    }

    [Fact(DisplayName = "Verify should fail and say where to put the originals when the folder does not exist")]
    public async Task Test8()
    {
        Given("a folder that does not exist");
        var missing = Path.Combine(_originals.Path, "missing");

        When("I verify it");
        var (exitCode, output) = await ToolRunner.RunAsync([KnownApk()], "verify", "--originals", missing);

        Then("I expect it to fail and name the folder");
        exitCode.Should().Be(1);
        output.Should().Contain($"There is no folder {missing}. Put your APK and device data backup there.");
    }

    [Fact(DisplayName = "Verify should follow a symbolic link when the folder links to originals kept elsewhere")]
    public async Task Test9()
    {
        Given("a folder that links to both originals");
        using var elsewhere = new TemporaryDirectory();
        foreach (var (name, contents) in new[] { (ApkName, _apk), ("backup.zip", SyntheticApk.Create(_deviceData)) })
        {
            var target = Path.Combine(elsewhere.Path, name);
            await File.WriteAllBytesAsync(target, contents, TestContext.Current.CancellationToken);
            File.CreateSymbolicLink(Path.Combine(_originals.Path, name), target);
        }

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect the linked files to be recognized");
        exitCode.Should().Be(0, output);
    }

    [Theory(DisplayName = "Verify should fail but say the files can still be tried when ")]
    [InlineData("the APK is another one", true, false, false)]
    [InlineData("the backup is from another version or language", false, true, false)]
    [InlineData("the backup is incomplete", false, false, true)]
    public async Task Test10(string _, bool otherApk, bool otherBackup, bool incomplete)
    {
        Given("an APK and a backup, one of which is not what Gareth is built for");
        Write("game.apk", otherApk ? SyntheticApk.Create(SyntheticOriginals.ApkEntries(SyntheticOriginals.Table()[..^1])) : _apk);
        var deviceData = otherBackup ? SyntheticOriginals.OtherLanguageDeviceDataEntries() : _deviceData;
        if (incomplete)
        {
            deviceData.Remove(SyntheticOriginals.CachedBundleEntry);
        }

        Write("backup.zip", SyntheticApk.Create(deviceData));

        When("I verify the folder");
        var (exitCode, output) = await VerifyAsync();

        Then("I expect it to fail, with a warning that they can be tried and what it is built for");
        exitCode.Should().Be(1);
        output.Should().Contain("WARNING: these are not the APK and the complete backup Gareth is built for.")
            .And.Contain("You can still try prepare and patch with them.")
            .And.Contain($"    SHA-256 {KnownApk().Sha256}");
        output.Contains("backup.zip: not the data Gareth is built for, all 2 files", StringComparison.Ordinal).Should().Be(otherBackup);
    }

    public void Dispose() => _originals.Dispose();

    private KnownApk KnownApk() => KnownApkFactory.For(SyntheticApk.Version, ApkName, _apk);

    private void Write(string name, byte[] contents) => File.WriteAllBytes(Path.Combine(_originals.Path, name), contents);

    private Task<(int ExitCode, string Output)> VerifyAsync() =>
        ToolRunner.RunAsync([KnownApk()], ClientPatches.ByVersion, SyntheticOriginals.Sources, "verify", "--originals", _originals.Path);
}
