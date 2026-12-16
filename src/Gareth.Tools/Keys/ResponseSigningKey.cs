using System.Security.Cryptography;

namespace Gareth.Tools.Keys;

public static class ResponseSigningKey
{
    public const int KeySizeInBits = 1024;

    public static string GeneratePem()
    {
        using var rsa = RSA.Create(KeySizeInBits);
        return rsa.ExportPkcs8PrivateKeyPem();
    }

    public static string PublicKeyOf(string privateKeyPem)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);
        return Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
    }

    public static string FingerprintOfPublicKey(string publicKeyBase64) =>
        Convert.ToHexStringLower(SHA256.HashData(Convert.FromBase64String(publicKeyBase64)));

    public static string FingerprintOf(string privateKeyPem)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);
        return Convert.ToHexStringLower(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()));
    }
}
