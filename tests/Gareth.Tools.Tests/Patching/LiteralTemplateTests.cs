using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Patching;

public class LiteralTemplateTests
{
    private static readonly PatchSettings Settings = new(ServerAddress.Parse("http://10.0.0.2:8899"), SyntheticApk.NewPublicKey());

    [Theory(DisplayName = "Literal template should point the literal at the server and pad it with slashes when its target is ")]
    [InlineData("the server", LiteralTarget.Server, "https://api.example.invalid/", "http://10.0.0.2:8899////////")]
    [InlineData("the maintenance notice", LiteralTarget.Maintenance, "https://example.invalid/maintenance/0123456789abcdef", "http://10.0.0.2:8899/maintenance////////////////////")]
    [InlineData("the asset CDN", LiteralTarget.Assets, "https://assets.example.invalid/assets/", "http://10.0.0.2:8899/assets///////////")]
    public void Test1(string _, LiteralTarget target, string stock, string expected)
    {
        When("I make the literal patch");
        var patch = new LiteralTemplate("address", stock, target, "An address.").For(Settings);

        Then("I expect the server address, padded to the original's length");
        patch.Patched.Should().Be(expected).And.HaveLength(stock.Length);
    }

    [Fact(DisplayName = "Literal template should put the server's public key in place of the client's when its target is the response key")]
    public void Test2()
    {
        When("I make the response key patch");
        var patch = new LiteralTemplate("key", SyntheticApk.StockKey, LiteralTarget.ResponseKey, "The key.").For(Settings);

        Then("I expect the server's key");
        patch.Patched.Should().Be(Settings.ResponsePublicKey);
    }

    [Fact(DisplayName = "Literal template should refuse a response key when it is not the same length as the client's")]
    public void Test3()
    {
        Given("a 2048-bit key");
        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        var settings = Settings with { ResponsePublicKey = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()) };

        When("I make the response key patch");
        var make = () => new LiteralTemplate("key", SyntheticApk.StockKey, LiteralTarget.ResponseKey, "The key.").For(settings);

        Then("I expect an error that says to use keygen");
        make.Should().Throw<OperatorException>().WithMessage("*must be RSA-1024*Make one with keygen.");
    }

    [Fact(DisplayName = "Literal template should refuse a server address when it is longer than the literal it replaces")]
    public void Test4()
    {
        When("I make a patch for a short literal");
        var make = () => new LiteralTemplate("short", "https://a.b/", LiteralTarget.Server, "Short.").For(Settings);

        Then("I expect an error that names both");
        make.Should().Throw<OperatorException>().WithMessage("'http://10.0.0.2:8899' is longer than the address it replaces, 'https://a.b/'.");
    }

    [Theory(DisplayName = "Literal template should tag the game API address with its region ")]
    [InlineData("when the tagged address fits", "http://10.0.0.2:8899", "http://10.0.0.2:8899/eu/////////////")]
    [InlineData("only when the tagged address fits, leaving it untagged otherwise", "http://abcdefghijklmnop.example:81", "http://abcdefghijklmnop.example:81//")]
    public void Test6(string _, string server, string expected)
    {
        Given("a server address");
        var settings = Settings with { Server = ServerAddress.Parse(server) };

        When("I make the patch for the European API address");
        var patch = new LiteralTemplate("api_host_eu", "https://api-eu.seiken-eom.wfs.games/", LiteralTarget.Api, "The API.", "eu").For(settings);

        Then("I expect the region after the address, padded to the original's length");
        patch.Patched.Should().Be(expected).And.HaveLength(36);
    }

    [Fact(DisplayName = "Client patches should fit the longest allowed server address in every literal of version 1.13.1")]
    public void Test5()
    {
        Given("a 34-character server address");
        var settings = Settings with { Server = ServerAddress.Parse("http://abcdefghijklmnop.example:81") };

        When("I make the literal patches");
        var literals = ClientPatches.Version1131.LiteralsFor(settings);

        Then("I expect each to be as long as the literal it replaces");
        literals.Should().HaveCount(12).And.AllSatisfy(literal => literal.Patched.Should().HaveLength(literal.Stock.Length));
    }
}
