using System.Security.Cryptography;
using Gareth.Tools.Keys;

namespace Gareth.Tools.Tests.Keys;

public class ResponseSigningKeyTests
{
    private const int StockPublicKeyBase64Length = 216;

    [Fact(DisplayName = "Response signing key should be the same size as the client's own key so the patch can swap one for the other")]
    public void Test1()
    {
        When("I generate a key");
        var pem = ResponseSigningKey.GeneratePem();

        Then("I expect an RSA-1024 key whose public key is as long, in base64, as the one in the client");
        using var rsa = RSA.Create();
        rsa.ImportFromPem(pem);
        rsa.KeySize.Should().Be(1024);
        Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()).Should().HaveLength(StockPublicKeyBase64Length);
    }

    [Fact(DisplayName = "Response signing key should fingerprint the public key with sha256 the way the server does")]
    public void Test2()
    {
        Given("a key");
        var pem = ResponseSigningKey.GeneratePem();

        When("I take its fingerprint");
        var fingerprint = ResponseSigningKey.FingerprintOf(pem);

        Then("I expect the sha256 of its subject public key info");
        using var rsa = RSA.Create();
        rsa.ImportFromPem(pem);
        fingerprint.Should().Be(Convert.ToHexStringLower(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo())));
    }
}
