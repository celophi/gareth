using System.Security.Cryptography;
using System.Text;
using Gareth.Tools.Android;

namespace Gareth.Tools.Tests.Android;

public sealed class ApkRebuilderTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly ApkSigningKey _key = ApkSigningKey.Create(new FixedTimeProvider(Now)).Key;

    [Fact(DisplayName = "Apk rebuilder should replace, remove and keep entries when it rebuilds an archive")]
    public void Test1()
    {
        Given("an archive with a stored entry, two deflated entries and an entry to drop");
        var source = TestZip.Create(
            ("resources.arsc", "kept as it is", true),
            ("classes.dex", "the original code", false),
            ("assets/notes.txt", "kept compressed", false),
            ("stamp-cert-sha256", "a stamp", false));

        When("I rebuild it with the code replaced and the stamp removed");
        var output = Rebuild(source, new() { ["classes.dex"] = Encoding.UTF8.GetBytes("the patched code") }, ["stamp-cert-sha256"]);

        Then("I expect the replaced entry, the kept entries and no stamp");
        TestZip.Read(output).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["resources.arsc"] = "kept as it is",
            ["classes.dex"] = "the patched code",
            ["assets/notes.txt"] = "kept compressed",
        });
    }

    [Fact(DisplayName = "Apk rebuilder should copy an unchanged entry's compressed bytes as they are")]
    public void Test2()
    {
        Given("an archive with a deflated entry");
        var source = TestZip.Create(("assets/notes.txt", new string('a', 10_000), false), ("classes.dex", "code", false));

        When("I rebuild it, changing a different entry");
        var output = Rebuild(source, new() { ["classes.dex"] = Encoding.UTF8.GetBytes("other code") }, []);

        Then("I expect the unchanged entry's compressed bytes to be identical");
        var before = new ZipReader(new MemoryStream(source));
        var after = new ZipReader(new MemoryStream(output));
        after.ReadRaw(after.Entry("assets/notes.txt")).Should().Equal(before.ReadRaw(before.Entry("assets/notes.txt")));
    }

    [Fact(DisplayName = "Apk rebuilder should start every stored entry's data on a 4-byte boundary")]
    public void Test3()
    {
        Given("an archive with stored entries whose names have different lengths");
        var source = TestZip.Create(("a", "x", true), ("bb", "yy", true), ("ccc", "zzz", true), ("dddd", "w", false));

        When("I rebuild it");
        var output = Rebuild(source, [], []);

        Then("I expect each stored entry's data to be aligned");
        var reader = new ZipReader(new MemoryStream(output));
        reader.Entries.Where(entry => entry.Method == ZipEntryRecord.Stored)
            .Should().AllSatisfy(entry => (reader.DataOffset(entry) % 4).Should().Be(0));
    }

    [Fact(DisplayName = "Apk rebuilder should sign the archive with APK Signature Scheme v2 and the given key")]
    public void Test4()
    {
        Given("an archive");
        var source = TestZip.Create(("classes.dex", "code", false));

        When("I rebuild it");
        var output = Rebuild(source, [], []);

        Then("I expect the signature to verify with the key's certificate");
        using var certificate = ApkSignatureVerifier.Verify(new MemoryStream(output));
        certificate.RawData.Should().Equal(_key.Certificate.RawData);
    }

    [Theory(DisplayName = "Apk signature verifier should reject a signed archive when ")]
    [InlineData("an entry's bytes change", 40)]
    [InlineData("the central directory changes", -30)]
    public void Test5(string _, int offset)
    {
        Given("a signed archive with one byte changed");
        var output = Rebuild(TestZip.Create(("classes.dex", new string('c', 200), true)), [], []);
        var position = offset >= 0 ? offset : output.Length + offset;
        output[position] ^= 0xff;

        When("I verify it");
        var verify = () => ApkSignatureVerifier.Verify(new MemoryStream(output));

        Then("I expect it to be rejected");
        verify.Should().Throw<Exception>();
    }

    [Fact(DisplayName = "Apk rebuilder should produce an archive that apksigner accepts")]
    public async Task Test6()
    {
        Given("the Android SDK's apksigner, if this machine has it");
        var apkSigner = AndroidSdk.BuildTool("apksigner");
        Assert.SkipUnless(apkSigner is not null, "The Android SDK build tools are not installed.");
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "rebuilt.apk");
        var source = TestZip.Create(("AndroidManifest.xml", "placeholder", false), ("classes.dex", "code", false), ("res/raw.bin", "raw", true));
        await File.WriteAllBytesAsync(path, Rebuild(source, new() { ["AndroidManifest.xml"] = Fixtures.Manifest() }, []),
            TestContext.Current.CancellationToken);

        When("apksigner verifies the rebuilt archive");
        var (exitCode, output) = await AndroidSdk.RunAsync(apkSigner!, "verify", "--verbose", path);

        Then("I expect it to pass with a v2 signature");
        exitCode.Should().Be(0, output);
        output.Should().Contain("Verified using v2 scheme (APK Signature Scheme v2): true");
    }

    [Fact(DisplayName = "Apk signing key should survive being saved as PEM and loaded again")]
    public void Test7()
    {
        Given("a new key and its PEM");
        var (key, pem) = ApkSigningKey.Create(new FixedTimeProvider(Now));
        using var created = key;

        When("I load the PEM");
        using var loaded = ApkSigningKey.Load(pem);

        Then("I expect the same certificate, with a private key that signs");
        loaded.Fingerprint.Should().Be(created.Fingerprint);
        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(loaded.PublicKey, out _);
        rsa.VerifyData(new byte[] { 1, 2, 3 }, loaded.Sign([1, 2, 3]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1).Should().BeTrue();
        loaded.Certificate.NotAfter.Should().BeAfter(Now.AddYears(29).UtcDateTime);
    }

    public void Dispose() => _key.Dispose();

    private byte[] Rebuild(byte[] source, Dictionary<string, byte[]> replacements, HashSet<string> removals)
    {
        using var output = new MemoryStream();
        ApkRebuilder.Rebuild(new ZipReader(new MemoryStream(source)), replacements, removals, output, _key);
        return output.ToArray();
    }
}
