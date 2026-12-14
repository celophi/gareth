using System.Security.Cryptography;
using System.Text;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Unit.Providers;

public sealed class RsaResponseSigningProviderTests : IDisposable
{
    private static readonly byte[] Body = Encoding.UTF8.GetBytes("wire bytes of a response");

    private readonly RSA _key = RSA.Create(1024);

    [Fact(DisplayName = "Rsa response signing provider should sign with sha1 and pkcs1 so the client can verify it")]
    public void Test1()
    {
        Given("a provider with a pkcs1 private key, as the reference server writes it");
        using var provider = new RsaResponseSigningProvider(_key.ExportRSAPrivateKeyPem());

        When("I sign a response body");
        var signature = provider.Sign(Body);

        Then("I expect the public key to verify the signature");
        _key.VerifyData(Body, Convert.FromBase64String(signature), HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1).Should().BeTrue();
    }

    [Fact(DisplayName = "Rsa response signing provider should accept a pkcs8 private key")]
    public void Test2()
    {
        Given("a provider with a pkcs8 private key");
        using var provider = new RsaResponseSigningProvider(_key.ExportPkcs8PrivateKeyPem());

        When("I sign a response body");
        var signature = provider.Sign(Body);

        Then("I expect the public key to verify the signature");
        _key.VerifyData(Body, Convert.FromBase64String(signature), HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1).Should().BeTrue();
    }

    [Fact(DisplayName = "Rsa response signing provider should fingerprint the public key with sha256")]
    public void Test3()
    {
        When("I create a provider");
        using var provider = new RsaResponseSigningProvider(_key.ExportRSAPrivateKeyPem());

        Then("I expect the sha256 of the public key's subject public key info");
        provider.PublicKeyFingerprint.Should().Be(Convert.ToHexStringLower(SHA256.HashData(_key.ExportSubjectPublicKeyInfo())));
    }

    [Fact(DisplayName = "Rsa response signing provider should throw when the pem holds no key")]
    public void Test4()
    {
        When("I create a provider from text that is not a key");
        var create = () => new RsaResponseSigningProvider("not a key");

        Then("I expect an argument error");
        create.Should().Throw<ArgumentException>();
    }

    public void Dispose() => _key.Dispose();
}
