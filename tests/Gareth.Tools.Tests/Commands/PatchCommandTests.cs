using Gareth.Testing;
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
    private readonly KnownApk[] _knownApks;

    public PatchCommandTests()
    {
        _originals = Path.Combine(_directory.Path, "originals");
        Directory.CreateDirectory(_originals);
        var apk = SyntheticApk.Create();
        File.WriteAllBytes(Path.Combine(_originals, "game.apk"), apk);
        _knownApks = [KnownApkFactory.For(SyntheticApk.Version, "game.apk", apk)];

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

    [Fact(DisplayName = "Patch should fail and say how to make one when there is no response-signing key")]
    public async Task Test4()
    {
        Given("no response-signing key");
        File.Delete(_responseKey);

        When("I patch");
        var (exitCode, output) = await PatchAsync("--server", "http://10.0.0.2:8899");

        Then("I expect it to fail and say to run keygen");
        exitCode.Should().Be(1);
        output.Should().Contain($"There is no response-signing key at {_responseKey}. Make one with start or keygen.");
    }

    [Theory(DisplayName = "Patch should fail and say why when ")]
    [InlineData("the originals folder has no APK", "empty", null, "There is no APK in")]
    [InlineData("the originals folder does not exist", "missing", null, "There is no APK in")]
    [InlineData("the given APK is not an APK at all", null, "notes.txt", "The warning above is the likely reason.")]
    [InlineData("the given APK does not exist", null, "missing.apk", "There is no file")]
    public async Task Test5(string _, string? originals, string? apk, string expectedMessage)
    {
        Given("no APK where the command looks");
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
        var (exitCode, output) = await ToolRunner.RunAsync(_knownApks, PatchSets(),
            ["patch", .. arguments, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output]);

        Then("I expect it to fail and say why");
        exitCode.Should().Be(1);
        output.Should().Contain(expectedMessage);
    }

    [Fact(DisplayName = "Patch should warn and carry on, naming the result after the APK, when it is not the one Gareth is built for")]
    public async Task Test9()
    {
        Given("an APK Gareth does not know, with the code and addresses where it expects them");
        var knownApks = new[] { KnownApkFactory.For(SyntheticApk.Version, "other.apk", [1, 2, 3]) };

        When("I patch");
        var (exitCode, output) = await ToolRunner.RunAsync(knownApks, PatchSets(),
            "patch", "--server", "http://10.0.0.2:8899", "--originals", _originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output);

        Then("I expect a warning and a patched APK");
        exitCode.Should().Be(0, output);
        output.Should().Contain("WARNING: game.apk is not the APK Gareth is built for, the Google Play release of 9.9.9 (1).").And.Contain($"Wrote {_output}");
    }

    [Fact(DisplayName = "Patch should fail and leave no APK when the code it changes is not where it expects")]
    public async Task Test10()
    {
        Given("an APK Gareth does not know, whose code is different");
        var entries = SyntheticApk.Entries();
        entries[ClientPatches.LibIl2CppEntry] = new byte[0x100];
        await File.WriteAllBytesAsync(Path.Combine(_originals, "game.apk"), SyntheticApk.Create(entries), TestContext.Current.CancellationToken);

        When("I patch");
        var (exitCode, output) = await PatchAsync("--server", "http://10.0.0.2:8899");

        Then("I expect it to fail, say what did not match and keep nothing");
        exitCode.Should().Be(1);
        output.Should().Contain("code_true: expected f30f1ef8fd7b01a9").And.Contain("The warning above is the likely reason.");
        File.Exists(_output).Should().BeFalse();
        File.Exists(_output + ".partial").Should().BeFalse();
    }

    [Fact(DisplayName = "Patch should use the address and APK that start remembered when none are given")]
    public async Task Test11()
    {
        Given("the settings start wrote, with an APK outside the originals folder");
        var apk = Path.Combine(_directory.Path, "elsewhere.apk");
        File.Move(Path.Combine(_originals, "game.apk"), apk);
        var settings = _directory.Write(".env", $"GARETH_ADDRESS=http://10.0.0.9:8900\nGARETH_APK='{apk}'\n");

        When("I patch without naming either");
        var (exitCode, output) = await PatchAsync("--settings", settings);

        Then("I expect both to be used");
        exitCode.Should().Be(0, output);
        output.Should().Contain($"Patching {apk} for http://10.0.0.9:8900");
    }

    [Fact(DisplayName = "Patch should look for the server's key in the data folder the settings name")]
    public async Task Test13()
    {
        Given("settings with another data folder, which has no key");
        var settings = _directory.Write(".env", "GARETH_DATA=./elsewhere\n");

        When("I patch without naming the key");
        var (exitCode, output) = await ToolRunner.RunAsync(
            _knownApks, PatchSets(), ["patch", "--server", "http://10.0.0.9:8900", "--settings", settings]);

        Then("I expect it to look there");
        exitCode.Should().Be(1);
        output.Should().Contain($"There is no response-signing key at {Path.Combine(_directory.Path, "elsewhere", "keys", "response-signing.pem")}.");
    }

    [Fact(DisplayName = "Patch should ask for the address when none is given or remembered")]
    public async Task Test12()
    {
        When("I patch without an address");
        var (exitCode, output) = await PatchAsync();

        Then("I expect it to fail and say how to give one");
        exitCode.Should().Be(1);
        output.Should().Contain("Say where phones will reach the server with --server, or run start first");
    }

    [Fact(DisplayName = "Patch should fail when there are no patches for the APK's version")]
    public async Task Test6()
    {
        When("I patch an APK whose version has no patch set");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownApks, new Dictionary<string, ClientPatchSet>(),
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
        var (exitCode, output) = await ToolRunner.RunAsync(_knownApks, patches,
            "patch", "--server", "http://10.0.0.2:8899", "--originals", _originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output);

        Then("I expect it to fail, list the problem and keep no APK");
        exitCode.Should().Be(1);
        output.Should().Contain("  classes.dex: header is not applied.").And.Contain("The patched APK failed its check, so it was not kept.");
        File.Exists(_output).Should().BeFalse();
        File.Exists(_output + ".partial").Should().BeFalse();
    }

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Patch should build and check the real client when the original APK is in data/originals")]
    public async Task Test8()
    {
        Given("the real originals, if this machine has them");
        var originals = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "originals"));
        GameData.Require(Directory.Exists(originals), $"The originals are not in {originals}.");

        When("I patch the real client");
        var (exitCode, output) = await ToolRunner.RunAsync(KnownApks.All, ClientPatches.ByVersion,
            "patch", "--server", "http://127.0.0.1:8899", "--originals", originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output);

        Then("I expect every patch to apply and the check to pass");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  code      Agreed_true").And.Contain("  literal   response_pubkey").And.Contain($"Wrote {_output}");
    }

    [Fact(DisplayName = "Patch should find the originals, the keys and the output folder next to the settings file when it is run from another folder")]
    public async Task Test14()
    {
        Given("a server folder with its originals, its response key and the signing key an earlier patch made");
        var server = Path.Combine(_directory.Path, "server");
        var originals = Path.Combine(server, "data", "originals");
        Directory.CreateDirectory(originals);
        File.Copy(Path.Combine(_originals, "game.apk"), Path.Combine(originals, "game.apk"));
        Directory.CreateDirectory(Path.Combine(server, "data", "server", "keys"));
        File.Copy(_responseKey, Path.Combine(server, "data", "server", "keys", "response-signing.pem"));
        Directory.CreateDirectory(Path.Combine(server, "data", "client"));
        var signingKey = Path.Combine(server, "data", "client", "apk-signing.pem");
        var (_, pem) = ApkSigningKey.Create(TimeProvider.System);
        await File.WriteAllTextAsync(signingKey, pem, TestContext.Current.CancellationToken);
        var settings = Path.Combine(server, ".env");
        await File.WriteAllTextAsync(settings, "GARETH_ADDRESS=http://10.0.0.9:8900\n", TestContext.Current.CancellationToken);

        When("I patch with only the settings file, from another folder");
        var (exitCode, output) = await ToolRunner.RunAsync(_knownApks, PatchSets(), ["patch", "--settings", settings]);

        Then("I expect the existing signing key used and the APK written next to it");
        exitCode.Should().Be(0, output);
        output.Should().NotContain("Made a new APK signing key").And.Contain($"Wrote {Path.Combine(server, "data", "client", "game_gareth.apk")}");
        (await File.ReadAllTextAsync(signingKey, TestContext.Current.CancellationToken)).Should().Be(pem);
    }

    [Fact(DisplayName = "Patch should build and check a Tower 1 Bingo APK when the operator selects that season")]
    public async Task Test15()
    {
        Given("a synthetic original APK with the two Bingo master tables");
        var (entries, source) = BingoTowerFixtures.ApkEntries();
        var original = SyntheticApk.Create(entries);
        await File.WriteAllBytesAsync(Path.Combine(_originals, "game.apk"), original, TestContext.Current.CancellationToken);
        var known = new[] { KnownApkFactory.For(SyntheticApk.Version, "game.apk", original) };

        When("I patch for Tower 1");
        var (exitCode, output) = await ToolRunner.RunAsync(known, PatchSets(),
            new Dictionary<string, Gareth.Tools.Preparing.ServerDataSource> { [SyntheticApk.Version] = source },
            "patch", "--server", "http://10.0.0.2:8899", "--bingo-tower", "1", "--originals", _originals,
            "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output);

        Then("I expect the patched APK to pass its check");
        exitCode.Should().Be(0, output);
        output.Should().Contain("  bingo     Tower 1 quests for Newbie sheets 5 and 6").And.Contain($"Wrote {_output}");
        File.Exists(_output).Should().BeTrue();
    }

    [Fact(DisplayName = "Patch should reject a Bingo Tower season other than 1 or 2")]
    public async Task Test16()
    {
        When("I choose an unsupported Tower season");
        var (exitCode, output) = await PatchAsync("--server", "http://10.0.0.2:8899", "--bingo-tower", "3");

        Then("I expect an actionable error and no APK");
        exitCode.Should().Be(1);
        output.Should().Contain("--bingo-tower must be 1 or 2.");
        File.Exists(_output).Should().BeFalse();
    }

    public void Dispose() => _directory.Dispose();

    private static Dictionary<string, ClientPatchSet> PatchSets() => new() { [SyntheticApk.Version] = SyntheticApk.Patches };

    private Task<(int ExitCode, string Output)> PatchAsync(params string[] arguments) =>
        ToolRunner.RunAsync(_knownApks, PatchSets(),
            ["patch", .. arguments, "--originals", _originals, "--response-key", _responseKey, "--signing-key", _signingKey, "--output", _output]);
}
