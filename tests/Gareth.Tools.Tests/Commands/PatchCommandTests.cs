using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Keys;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Commands;

public sealed class PatchCommandTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly string _originals;
    private readonly string _responseKey;
    private readonly string _signingKey;
    private readonly string _output;
    private readonly KnownOriginal[] _knownOriginals;

    public PatchCommandTests()
    {
        _originals = Path.Combine(_directory.Path, "originals");
        Directory.CreateDirectory(_originals);
        var apk = SyntheticApk.Create();
        File.WriteAllBytes(Path.Combine(_originals, "game.apk"), apk);
        _knownOriginals = [new KnownOriginal(OriginalKind.Apk, SyntheticApk.Version, "game.apk", apk.Length, Convert.ToHexStringLower(SHA256.HashData(apk)))];

        _responseKey = _directory.Write("response-signing.pem", ResponseSigningKey.GeneratePem());
        _signingKey = Path.Combine(_directory.Path, "client", "apk-signing.pem");
        _output = Path.Combine(_directory.Path, "client", "game_gareth.apk");
    }

    [Fact(DisplayName = "Patch should build a signed APK for the server and list every patch when the originals and keys are in place")]
    public async Task Test1()
    {
        When("I patch for my server");
        var (exitCode, output) = await PatchAsync("--server", "http://10.0.0.2:8899");

        Then("I expect it to succeed and make a signing key");
        exitCode.Should().Be(0, output);
        output.Should().Contain($"Made a new APK signing key at {_signingKey}.");

        Then("I expect every patch listed, and the APK written and signed with that key");
        output.Should().Contain("  code      code_true").And.Contain("  dex       dex_skip").And.Contain("  literal   key").And.Contain("  manifest  cleartext")
            .And.Contain($"Wrote {_output}")
            .And.Contain($"  checks responses with {ResponseSigningKey.FingerprintOf(await File.ReadAllTextAsync(_responseKey, TestContext.Current.CancellationToken))}");
        using var key = ApkSigningKey.Load(await File.ReadAllTextAsync(_signingKey, TestContext.Current.CancellationToken));
        await using var apk = File.OpenRead(_output);
        using var certificate = ApkSignatureVerifier.Verify(apk);
        certificate.RawData.Should().Equal(key.Certificate.RawData);
        File.Exists(_output + ".partial").Should().BeFalse();
    }

    [Fact(DisplayName = "Patch should sign with the existing key when there is one, so players can update")]
    public async Task Test2()
    {
        Given("an APK patched once, which made a signing key");
        await PatchAsync("--server", "http://10.0.0.2:8899");
        var firstKey = await File.ReadAllTextAsync(_signingKey, TestContext.Current.CancellationToken);

        When("I patch again for a new address");
        var (exitCode, output) = await PatchAsync("--server", "http://10.0.0.3:8899");

        Then("I expect the same key to be used");
        exitCode.Should().Be(0, output);
        output.Should().NotContain("Made a new APK signing key");
        (await File.ReadAllTextAsync(_signingKey, TestContext.Current.CancellationToken)).Should().Be(firstKey);
    }

    [Fact(DisplayName = "Patch should fail without writing an APK when the server address is not valid")]
    public async Task Test3()
    {
        When("I patch for an address with a path");
        var (exitCode, output) = await PatchAsync("--server", "http://10.0.0.2:8899/game");

        Then("I expect it to fail and say why");
        exitCode.Should().Be(1);
        output.Should().Contain("must be only a scheme, a host and a port");
        File.Exists(_output).Should().BeFalse();
    }

    [Fact(DisplayName = "Patch should fail and point to keygen when there is no response-signing key")]
    public async Task Test4()
    {
        Given("no response-signing key");
        File.Delete(_responseKey);

        When("I patch");
        var (exitCode, output) = await PatchAsync("--server", "http://10.0.0.2:8899");

        Then("I expect it to fail and say to run keygen");
        exitCode.Should().Be(1);
        output.Should().Contain($"There is no response-signing key at {_responseKey}. Make one with keygen.");
    }

    [Theory(DisplayName = "Patch should fail and point to verify when ")]
    [InlineData("the originals folder has no supported APK", "empty", null, "There is no supported APK in")]
    [InlineData("the originals folder does not exist", "missing", null, "There is no supported APK in")]
    [InlineData("the given APK is not a supported one", null, "notes.txt", "is not a supported APK. Run verify to see the supported versions.")]
    [InlineData("the given APK does not exist", null, "missing.apk", "There is no file")]
    public async Task Test5(string _, string? originals, string? apk, string expectedMessage)
    {
        Given("no supported APK where the command looks");
        Directory.CreateDirectory(Path.Combine(_directory.Path, "empty"));
        _directory.Write("notes.txt", "not an APK");
        var arguments = new List<string> { "--server", "http://10.0.0.2:8899" };
        if (originals is not null)
        {
            arguments.AddRange(["--originals", Path.Combine(_directory.Path, originals)]);
        }

        if (apk is not null)
        {
            arguments.AddRange(["--apk", Path.Combine(_directory.Path, apk)]);
        }

        When("I patch");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, PatchSets(),
            ["patch", .. arguments, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output]);

        Then("I expect it to fail and say why");
        exitCode.Should().Be(1);
        output.Should().Contain(expectedMessage);
    }

    [Fact(DisplayName = "Patch should fail when there are no patches for the APK's version")]
    public async Task Test6()
    {
        When("I patch an APK whose version has no patch set");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, new Dictionary<string, ClientPatchSet>(),
            "patch", "--server", "http://10.0.0.2:8899", "--originals", _originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output);

        Then("I expect it to fail and name the version");
        exitCode.Should().Be(1);
        output.Should().Contain($"There are no patches for version {SyntheticApk.Version}.");
    }

    [Fact(DisplayName = "Patch should delete the APK and list the problems when the patched APK fails its check")]
    public async Task Test7()
    {
        Given("a dex patch inside the header, which fixing the header overwrites");
        var dex = SyntheticApk.Entries()[ClientPatches.DexEntry];
        var headerPatch = new BytePatch("header", 16, Convert.ToHexStringLower(dex.AsSpan(16, 4)), "00000000", "Lands in the header.");
        var patches = new Dictionary<string, ClientPatchSet> { [SyntheticApk.Version] = SyntheticApk.Patches with { Dex = [headerPatch] } };

        When("I patch");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownOriginals, patches,
            "patch", "--server", "http://10.0.0.2:8899", "--originals", _originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output);

        Then("I expect it to fail, list the problem and keep no APK");
        exitCode.Should().Be(1);
        output.Should().Contain("  classes.dex: header is not applied.").And.Contain("The patched APK failed its check, so it was not kept.");
        File.Exists(_output).Should().BeFalse();
        File.Exists(_output + ".partial").Should().BeFalse();
    }

    [Fact(DisplayName = "Patch should build and check the real client when the original APK is in data/originals")]
    public async Task Test8()
    {
        Given("the real originals, if this machine has them");
        var originals = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "originals"));
        Assert.SkipUnless(Directory.Exists(originals), $"The originals are not in {originals}.");

        When("I patch the real client");
        var (exitCode, output) = await ToolRunner.RunAsync(KnownOriginals.All, ClientPatches.ByVersion,
            "patch", "--server", "http://127.0.0.1:8899", "--originals", originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output);

        Then("I expect every patch to apply and the check to pass");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  code      Agreed_true").And.Contain("  literal   response_pubkey").And.Contain($"Wrote {_output}");
    }

    public void Dispose() => _directory.Dispose();

    private static Dictionary<string, ClientPatchSet> PatchSets() => new() { [SyntheticApk.Version] = SyntheticApk.Patches };

    private Task<(int ExitCode, string Output)> PatchAsync(params string[] arguments) =>
        ToolRunner.RunAsync(_knownOriginals, PatchSets(),
            ["patch", .. arguments, "--originals", _originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output]);
}
