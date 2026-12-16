using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Gareth.Tools.Android;

public sealed class ApkSigningKey : IDisposable
{
    private const int KeySizeInBits = 2048;
    private const int ValidityInYears = 30;

    private ApkSigningKey(X509Certificate2 certificate) => Certificate = certificate;

    public X509Certificate2 Certificate { get; }

    public string Fingerprint => Convert.ToHexStringLower(SHA256.HashData(Certificate.RawData));

    public static (ApkSigningKey Key, string Pem) Create(TimeProvider timeProvider)
    {
        using var rsa = RSA.Create(KeySizeInBits);
        var request = new CertificateRequest("CN=Gareth client", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = timeProvider.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddYears(ValidityInYears));

        var pem = rsa.ExportPkcs8PrivateKeyPem() + "\n" + certificate.ExportCertificatePem() + "\n";
        return (Load(pem), pem);
    }

    public static ApkSigningKey Load(string pem) => new(X509Certificate2.CreateFromPem(pem, pem));

    public byte[] Sign(byte[] data)
    {
        using var rsa = Certificate.GetRSAPrivateKey()
            ?? throw new InvalidOperationException("The APK signing key has no RSA private key.");
        return rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    public byte[] PublicKey => Certificate.PublicKey.ExportSubjectPublicKeyInfo();

    public void Dispose() => Certificate.Dispose();
}
