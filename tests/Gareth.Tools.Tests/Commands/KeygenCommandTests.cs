using Gareth.Tools.Keys;

namespace Gareth.Tools.Tests.Commands;

public sealed class KeygenCommandTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();

    [Fact(DisplayName = "Keygen should write a new private key and print its fingerprint when there is no key yet")]
    public async Task Test1()
    {
        Given("a key path in a folder that does not exist yet");
        var path = Path.Combine(_directory.Path, "keys", "response-signing.pem");

        When("I make a key");
        var (exitCode, output) = await ToolRunner.RunAsync([], "keygen", "--output", path);

        Then("I expect it to succeed and write a private key");
        exitCode.Should().Be(0);
        var pem = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        pem.Should().StartWith("-----BEGIN PRIVATE KEY-----");

        Then("I expect it to print the key's fingerprint");
        output.Should().Contain($"Wrote a new key to {path}, fingerprint {ResponseSigningKey.FingerprintOf(pem)}.");
    }

    [Fact(DisplayName = "Keygen should keep the existing key when there is one and --force is not given")]
    public async Task Test2()
    {
        Given("an existing key");
        var path = Path.Combine(_directory.Path, "response-signing.pem");
        var existing = ResponseSigningKey.GeneratePem();
        await File.WriteAllTextAsync(path, existing, TestContext.Current.CancellationToken);

        When("I make a key without --force");
        var (exitCode, output) = await ToolRunner.RunAsync([], "keygen", "--output", path);

        Then("I expect it to succeed and leave the key as it was");
        exitCode.Should().Be(0);
        (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).Should().Be(existing);
        output.Should().Contain($"Kept the existing key at {path}, fingerprint {ResponseSigningKey.FingerprintOf(existing)}.");
    }

    [Fact(DisplayName = "Keygen should replace the existing key when --force is given")]
    public async Task Test3()
    {
        Given("an existing key");
        var path = Path.Combine(_directory.Path, "response-signing.pem");
        var existing = ResponseSigningKey.GeneratePem();
        await File.WriteAllTextAsync(path, existing, TestContext.Current.CancellationToken);

        When("I make a key with --force");
        var (exitCode, _) = await ToolRunner.RunAsync([], "keygen", "--output", path, "--force");

        Then("I expect a different key in its place");
        exitCode.Should().Be(0);
        (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).Should().NotBe(existing);
    }

    public void Dispose() => _directory.Dispose();
}
