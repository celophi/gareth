using System.Text;
using Gareth.Tools.Android;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Patching;

public sealed class ApkPatcherTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly PatchSettings Settings = new(ServerAddress.Parse("http://10.0.0.2:8899"), SyntheticApk.NewPublicKey());
    private static readonly PatchSettings HttpsSettings = Settings with { Server = ServerAddress.Parse("https://play.example.net") };

    private readonly byte[] _original = SyntheticApk.Create();
    private readonly ApkSigningKey _key = ApkSigningKey.Create(new FixedTimeProvider(Now)).Key;

    [Fact(DisplayName = "Apk patcher should apply every patch, drop the source stamp and sign the APK")]
    public void Test1()
    {
        When("I patch the APK");
        var patched = Patch();

        Then("I expect the code, dex, literals and manifest patched");
        var reader = new ZipReader(new MemoryStream(patched));
        reader.Read(reader.Entry(ClientPatches.LibIl2CppEntry)).AsSpan(SyntheticApk.CodeOffset, 8).ToArray()
            .Should().Equal(Convert.FromHexString("20008052c0035fd6"));
        reader.Read(reader.Entry(ClientPatches.DexEntry)).AsSpan(SyntheticApk.DexOffset, 4).ToArray()
            .Should().Equal(Convert.FromHexString("29007301"));
        var metadata = Encoding.UTF8.GetString(reader.Read(reader.Entry(ClientPatches.MetadataEntry)));
        metadata.Should().Contain("http://10.0.0.2:8899////////\0http://10.0.0.2:8899/maintenance")
            .And.Contain(Settings.ResponsePublicKey)
            .And.NotContain(SyntheticApk.StockKey);
        AndroidBinaryXml.Parse(reader.Read(reader.Entry(ClientPatches.ManifestEntry))).Elements()
            .Single(element => element.Name == "application").Attributes.Should().Contain(attribute => attribute.Name == "usesCleartextTraffic");

        Then("I expect a new build date, so Unity extracts the patched metadata again over an older install");
        var bootConfig = Encoding.UTF8.GetString(reader.Read(reader.Entry(ClientPatches.BootConfigEntry)));
        bootConfig.Should().StartWith("wait-for-native-debugger=0\nbuildDate=").And.NotContain(SyntheticApk.BuildDate.ToString(System.Globalization.CultureInfo.InvariantCulture));

        Then("I expect no source stamp, and a valid signature");
        reader.Entries.Should().NotContain(entry => entry.Name == ClientPatches.SourceStampEntry);
        using var certificate = ApkSignatureVerifier.Verify(new MemoryStream(patched));
    }

    [Fact(DisplayName = "Apk check should find nothing wrong when the APK was patched by the patcher")]
    public void Test2()
    {
        Given("a patched APK");
        var patched = Patch();

        When("I check it against the original");
        var errors = ApkCheck.Compare(new MemoryStream(_original), new MemoryStream(patched), SyntheticApk.Patches, Settings, _key);

        Then("I expect no errors");
        errors.Should().BeEmpty();
    }

    [Theory(DisplayName = "Apk check should report the problem when ")]
    [InlineData("an entry no patch touches changed", "assets/bin/Data/other.bytes changed, but no patch changes it.")]
    [InlineData("the code changed outside a patch", "lib/arm64-v8a/libil2cpp.so: byte 0x10 changed, but no patch changes it.")]
    [InlineData("a code patch is missing", "lib/arm64-v8a/libil2cpp.so: code_true is not applied.")]
    [InlineData("the code changed size", "lib/arm64-v8a/libil2cpp.so: the size changed from 256 to 257 bytes.")]
    [InlineData("a literal is missing", "assets/bin/Data/Managed/Metadata/global-metadata.dat: api is not applied.")]
    [InlineData("the metadata changed outside a literal", "assets/bin/Data/Managed/Metadata/global-metadata.dat: byte 0x30 changed, but no patch changes it.")]
    [InlineData("the dex header is stale", "classes.dex: the header checksum or signature is wrong.")]
    [InlineData("the manifest is not patched", "AndroidManifest.xml: it changed in a way the patches do not explain.")]
    [InlineData("the manifest changed in another way", "AndroidManifest.xml: it changed in a way the patches do not explain.")]
    [InlineData("the Play Store query is missing", "AndroidManifest.xml: query_play_store is not applied.")]
    [InlineData("the Play services query is missing", "AndroidManifest.xml: query_play_services is not applied.")]
    [InlineData("the manifest asks for one more package", "AndroidManifest.xml: it changed in a way the patches do not explain.")]
    [InlineData("the build date is the original's", "assets/bin/Data/boot.config: it is not the original with the buildDate the patched metadata gives.")]
    [InlineData("the boot config changed in another way", "assets/bin/Data/boot.config: it is not the original with the buildDate the patched metadata gives.")]
    [InlineData("the source stamp is still there", "The patched APK does not have the original's entries, in the original's order, less the source stamp.")]
    [InlineData("it is signed with another key", "The APK is signed, but not with the APK signing key.")]
    public void Test3(string problem, string expectedError)
    {
        Given("a patched APK with the problem");
        var tampered = Tamper(problem);

        When("I check it against the original");
        var errors = ApkCheck.Compare(new MemoryStream(_original), new MemoryStream(tampered), SyntheticApk.Patches, Settings, _key);

        Then("I expect the problem to be reported");
        errors.Should().Contain(expectedError);
    }

    [Fact(DisplayName = "Apk check should report a broken signature when the signing block changed after signing")]
    public void Test4()
    {
        Given("a patched APK with a byte of its signer's public key changed");
        var patched = Patch();
        var footer = patched.AsSpan().LastIndexOf("APK Sig Block 42"u8);
        patched[footer - 8 - 30] ^= 0xff;

        When("I check it against the original");
        var errors = ApkCheck.Compare(new MemoryStream(_original), new MemoryStream(patched), SyntheticApk.Patches, Settings, _key);

        Then("I expect a signature error and nothing else");
        errors.Should().ContainSingle().Which.Should().StartWith("The APK signature does not verify:");
    }

    [Fact(DisplayName = "Apk patcher should add package visibility without allowing cleartext when the address is https")]
    public void Test5()
    {
        When("I patch the APK for an https address");
        var patched = Patch(HttpsSettings);

        Then("I expect the Google package queries, with no cleartext attribute");
        var reader = new ZipReader(new MemoryStream(patched));
        var elements = AndroidBinaryXml.Parse(reader.Read(reader.Entry(ClientPatches.ManifestEntry))).Elements();
        elements.Single(element => element.Name == "application").Attributes.Should().NotContain(attribute => attribute.Name == "usesCleartextTraffic");
        elements.Where(element => element.Name == "package").SelectMany(element => element.Attributes)
            .Select(attribute => attribute.Value).Should().Equal("com.android.vending", "com.google.android.gms");

        Then("I expect the check to find nothing wrong");
        ApkCheck.Compare(new MemoryStream(_original), new MemoryStream(patched), SyntheticApk.Patches, HttpsSettings, _key).Should().BeEmpty();
    }

    [Fact(DisplayName = "Apk check should report a changed manifest when the address is https")]
    public void Test6()
    {
        Given("an APK patched with the cleartext attribute");
        var patched = Patch();

        When("I check it as if it were patched for an https address");
        var errors = ApkCheck.Compare(new MemoryStream(_original), new MemoryStream(patched), SyntheticApk.Patches, HttpsSettings, _key);

        Then("I expect the manifest reported");
        errors.Should().Contain("AndroidManifest.xml: it changed in a way the patches do not explain.");
    }

    [Fact(DisplayName = "Apk check should find nothing wrong when the original already asked to see one of the packages")]
    public void Test7()
    {
        Given("an original whose manifest already asks to see the Play Store, patched");
        var entries = SyntheticApk.Entries();
        var manifest = AndroidBinaryXml.Parse(entries[ClientPatches.ManifestEntry]);
        manifest.AddPackageQuery("com.android.vending");
        entries[ClientPatches.ManifestEntry] = manifest.ToBytes();
        var original = SyntheticApk.Create(entries);
        using var patched = new MemoryStream();
        ApkPatcher.Patch(new MemoryStream(original), patched, SyntheticApk.Patches, Settings, _key);

        When("I check it against that original");
        var errors = ApkCheck.Compare(new MemoryStream(original), patched, SyntheticApk.Patches, Settings, _key);

        Then("I expect no errors");
        errors.Should().BeEmpty();
    }

    public void Dispose() => _key.Dispose();

    private byte[] Patch(PatchSettings? settings = null)
    {
        using var output = new MemoryStream();
        ApkPatcher.Patch(new MemoryStream(_original), output, SyntheticApk.Patches, settings ?? Settings, _key);
        return output.ToArray();
    }

    private byte[] Tamper(string problem)
    {
        var reader = new ZipReader(new MemoryStream(Patch()));
        var entries = reader.Entries.ToDictionary(entry => entry.Name, reader.Read);
        var originals = SyntheticApk.Entries();
        var removals = new HashSet<string> { ClientPatches.SourceStampEntry };
        var signer = _key;
        using var otherKey = ApkSigningKey.Create(new FixedTimeProvider(Now)).Key;

        switch (problem)
        {
            case "an entry no patch touches changed":
                entries["assets/bin/Data/other.bytes"] = Encoding.UTF8.GetBytes("changed");
                break;
            case "the code changed outside a patch":
                entries[ClientPatches.LibIl2CppEntry][0x10] ^= 1;
                break;
            case "a code patch is missing":
                entries[ClientPatches.LibIl2CppEntry] = originals[ClientPatches.LibIl2CppEntry];
                break;
            case "the code changed size":
                entries[ClientPatches.LibIl2CppEntry] = [.. entries[ClientPatches.LibIl2CppEntry], 0];
                break;
            case "a literal is missing":
                var metadata = entries[ClientPatches.MetadataEntry];
                Encoding.UTF8.GetBytes(SyntheticApk.ApiAddress).CopyTo(metadata, Encoding.UTF8.GetString(metadata).IndexOf("http://10.0.0.2:8899////////", StringComparison.Ordinal));
                break;
            case "the metadata changed outside a literal":
                entries[ClientPatches.MetadataEntry][0x30] ^= 1;
                break;
            case "the dex header is stale":
                entries[ClientPatches.DexEntry][0x90] ^= 1;
                break;
            case "the build date is the original's":
                entries[ClientPatches.BootConfigEntry] = originals[ClientPatches.BootConfigEntry];
                break;
            case "the boot config changed in another way":
                entries[ClientPatches.BootConfigEntry] = [.. entries[ClientPatches.BootConfigEntry], .. "\nextra=1"u8.ToArray()];
                break;
            case "the manifest is not patched":
                entries[ClientPatches.ManifestEntry] = originals[ClientPatches.ManifestEntry];
                break;
            case "the manifest changed in another way":
                var manifest = AndroidBinaryXml.Parse(entries[ClientPatches.ManifestEntry]);
                manifest.SetBooleanAttribute("application", ApkPatcher.AndroidNamespace, "allowBackup", 0x01010280, true);
                entries[ClientPatches.ManifestEntry] = manifest.ToBytes();
                break;
            case "the Play Store query is missing":
                entries[ClientPatches.ManifestEntry] = ManifestWithQueries(originals, "com.google.android.gms");
                break;
            case "the Play services query is missing":
                entries[ClientPatches.ManifestEntry] = ManifestWithQueries(originals, "com.android.vending");
                break;
            case "the manifest asks for one more package":
                entries[ClientPatches.ManifestEntry] = ManifestWithQueries(originals, "com.android.vending", "com.google.android.gms", "com.example.other");
                break;
            case "the source stamp is still there":
                removals.Clear();
                break;
            case "it is signed with another key":
                signer = otherKey;
                break;
        }

        using var output = new MemoryStream();
        ApkRebuilder.Rebuild(new ZipReader(new MemoryStream(_original)), entries, removals, output, signer);
        return output.ToArray();
    }

    private static byte[] ManifestWithQueries(Dictionary<string, byte[]> originals, params string[] packages)
    {
        var manifest = AndroidBinaryXml.Parse(originals[ClientPatches.ManifestEntry]);
        manifest.SetBooleanAttribute("application", ApkPatcher.AndroidNamespace, "usesCleartextTraffic", 0x010104ec, true);
        foreach (var package in packages)
        {
            manifest.AddPackageQuery(package);
        }

        return manifest.ToBytes();
    }
}
