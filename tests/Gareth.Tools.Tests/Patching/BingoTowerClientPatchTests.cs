using System.Text.Json;
using Gareth.Shared.MasterData;
using Gareth.Tools.Android;
using Gareth.Tools.MasterData;
using Gareth.Tools.Patching;
using Gareth.Tools.Unity;

namespace Gareth.Tools.Tests.Patching;

public sealed class BingoTowerClientPatchTests
{
    private static readonly MasterTableLayout MissionLayout = new("MasterMission",
    [
        new("Id", MasterColumnType.LongNumber, 1),
        new("Release", MasterColumnType.Text, 0),
        new("Quest", MasterColumnType.Text, 8),
    ]);

    private static readonly MasterTableLayout CellLayout = new("MasterBingoMissionCell",
    [
        new("Id", MasterColumnType.LongNumber, 1),
        new("Release", MasterColumnType.Text, 0),
    ]);

    [Theory(DisplayName = "Tower 1 Bingo should patch the two center tiles while preserving every other asset when the bundle ")]
    [InlineData("is LZ4 compressed", SyntheticBundle.Lz4)]
    [InlineData("keeps its block list at the end", SyntheticBundle.UncompressedInfoAtEnd)]
    public void Test1(string _, int flags)
    {
        Given("a synthetic encrypted master bundle");
        var original = BingoTowerFixtures.Bundle(flags);
        var source = BingoTowerFixtures.Source(4);
        byte[] metadata = [0, 1, 2, 3, .. BingoTowerFixtures.Password];

        When("I patch the Newbie Bingo Tower season");
        var patched = BingoTowerClientPatch.Apply(original, metadata, source);

        Then("I expect only the two targeted missions and cells to use Tower 1");
        var before = AssetBundle.Read(original);
        var after = AssetBundle.Read(patched);
        var missions = Rows(after, MissionLayout);
        missions[0].GetProperty("Quest").GetString().Should().Be("210040001102");
        missions[1].GetProperty("Quest").GetString().Should().Be("210040001110");
        missions.Take(2).Should().AllSatisfy(row => row.GetProperty("Release").GetString().Should().Be("release.event_tower1_close"));
        missions[2].GetProperty("Quest").GetString().Should().Be("invented-quest");
        var cells = Rows(after, CellLayout);
        cells.Take(2).Should().AllSatisfy(row => row.GetProperty("Release").GetString().Should().Be("release.event_tower1_close"));
        cells[2].GetProperty("Release").GetString().Should().Be("invented-release-value");
        after.ReadTextAsset("Assets/AssetBundles/Master/Other.bytes")
            .Should().Equal(before.ReadTextAsset("Assets/AssetBundles/Master/Other.bytes"));
        UnityBundle.ReadLength(new MemoryStream(patched)).Should().Be(patched.Length);
        UnityBundle.ReadFiles(patched).Keys.Should().Equal(UnityBundle.ReadFiles(original).Keys);
    }

    [Fact(DisplayName = "Tower 1 Bingo should reject an APK whose master bundle has no required cell table")]
    public void Test2()
    {
        Given("a master bundle without the Bingo cells");
        var mission = AssetBundle.Read(BingoTowerFixtures.Bundle()).ReadTextAsset(MissionLayout.AssetPath);
        var bundle = SyntheticBundle.Create(new Dictionary<string, byte[]>
        {
            [MissionLayout.AssetPath] = mission,
        });
        byte[] metadata = [.. BingoTowerFixtures.Password];

        When("I patch it");
        var act = () => BingoTowerClientPatch.Apply(bundle, metadata, BingoTowerFixtures.Source(0));

        Then("I expect an explicit error");
        act.Should().Throw<InvalidDataException>().WithMessage("The Unity file has no text asset MasterBingoMissionCell.");
    }

    [Fact(DisplayName = "Tower 1 Bingo should reject metadata without the master data password")]
    public void Test3()
    {
        When("I patch with incomplete metadata");
        var act = () => BingoTowerClientPatch.Apply(BingoTowerFixtures.Bundle(), new byte[63], BingoTowerFixtures.Source(0));

        Then("I expect an explicit error");
        act.Should().Throw<InvalidDataException>().WithMessage("global-metadata.dat is too short to hold the master data password.");
    }

    [Fact(DisplayName = "APK patch and check should accept a signed Tower 1 client and reject an unpatched master bundle")]
    public void Test4()
    {
        Given("a synthetic original APK with both Bingo master tables");
        var (entries, source) = BingoTowerFixtures.ApkEntries();
        var original = SyntheticApk.Create(entries);
        var settings = new PatchSettings(ServerAddress.Parse("http://10.0.0.2:8899"), SyntheticApk.NewPublicKey(), 1);
        using var key = ApkSigningKey.Create(TimeProvider.System).Key;

        When("I patch and check its signature and content");
        using var output = new MemoryStream();
        ApkPatcher.Patch(new MemoryStream(original), output, SyntheticApk.Patches, settings, key, source);
        var patched = output.ToArray();

        Then("I expect the check to accept the Tower 1 APK");
        ApkCheck.Compare(new MemoryStream(original), new MemoryStream(patched), SyntheticApk.Patches, settings, key, source).Should().BeEmpty();
        var after = new ZipReader(new MemoryStream(patched));
        after.Read(after.Entry(source.MasterBundleEntry)).Should().NotEqual(entries[source.MasterBundleEntry]);

        Then("I expect the check to reject an APK with the original bundle restored");
        var tamperedEntries = after.Entries.ToDictionary(entry => entry.Name, after.Read);
        tamperedEntries[source.MasterBundleEntry] = entries[source.MasterBundleEntry];
        using var tampered = new MemoryStream();
        ApkRebuilder.Rebuild(new ZipReader(new MemoryStream(original)), tamperedEntries,
            new HashSet<string> { ClientPatches.SourceStampEntry }, tampered, key);
        ApkCheck.Compare(new MemoryStream(original), new MemoryStream(tampered.ToArray()), SyntheticApk.Patches, settings, key, source)
            .Should().Contain($"{source.MasterBundleEntry}: it is not the original with the Tower 1 Bingo patch.");
    }

    [Fact(DisplayName = "APK check should reject Tower 1 mode when the bundle source is missing")]
    public void Test5()
    {
        Given("a signed synthetic APK patched for the default Tower season");
        var original = SyntheticApk.Create();
        var settings = new PatchSettings(ServerAddress.Parse("http://10.0.0.2:8899"), SyntheticApk.NewPublicKey());
        using var key = ApkSigningKey.Create(TimeProvider.System).Key;
        using var output = new MemoryStream();
        ApkPatcher.Patch(new MemoryStream(original), output, SyntheticApk.Patches, settings, key);

        When("I check it as a Tower 1 APK without a bundle source");
        var errors = ApkCheck.Compare(new MemoryStream(original), new MemoryStream(output.ToArray()),
            SyntheticApk.Patches, settings with { BingoTower = 1 }, key);

        Then("I expect it to reject the missing validation context");
        errors.Should().Contain("Tower 1 Bingo check needs a master bundle source for this APK version.");
    }

    private static List<JsonElement> Rows(AssetBundle bundle, MasterTableLayout layout)
    {
        var encrypted = bundle.ReadTextAsset(layout.AssetPath);
        var plain = MasterDataCipher.Decrypt(encrypted, BingoTowerFixtures.Password);
        using var output = new MemoryStream();
        new MasterTable(plain).WriteJson(layout, output);
        return JsonDocument.Parse(output.ToArray()).RootElement.EnumerateArray().ToList();
    }
}
