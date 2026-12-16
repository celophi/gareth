using System.Security.Cryptography;

namespace Gareth.Infrastructure.Providers.Signing;

internal sealed class RsaResponseSigningProvider : IResponseSigningProvider, IDisposable
{
    private readonly RSA _rsa;

    public RsaResponseSigningProvider(string privateKeyPem)
    {
        _rsa = RSA.Create();
        _rsa.ImportFromPem(privateKeyPem);
        PublicKeyFingerprint = Convert.ToHexStringLower(SHA256.HashData(_rsa.ExportSubjectPublicKeyInfo()));
    }

    public string PublicKeyFingerprint { get; }

    public static RsaResponseSigningProvider FromPemFile(string privateKeyPath) =>
        File.Exists(privateKeyPath)
            ? new(File.ReadAllText(privateKeyPath))
            : throw new InvalidOperationException(
                $"There is no response signing key at '{privateKeyPath}'. Make one with the keygen tool and set Signing:PrivateKeyPath to it.");

    public string Sign(byte[] data) =>
        Convert.ToBase64String(_rsa.SignData(data, HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1));

    public void Dispose() => _rsa.Dispose();
}
