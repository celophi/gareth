using System.Security.Cryptography;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public sealed record DevicePublicKey
{
    private DevicePublicKey(string pem)
    {
        Pem = pem;
    }

    public string Pem { get; }

    public static DevicePublicKey Parse(string? pem) =>
        string.IsNullOrWhiteSpace(pem) ? throw new GameException(GameErrorType.DevicePublicKeyMissing) : new DevicePublicKey(pem);

    public static DevicePublicKey ParseVerifiable(string? pem) =>
        Parse(pem) is var key && key.CanVerify() ? key : throw new GameException(GameErrorType.DevicePublicKeyInvalid);

    public bool CanVerify()
    {
        using var rsa = RSA.Create();

        return TryImportInto(rsa);
    }

    public bool Verifies(byte[] content, string? signature)
    {
        var signatureBytes = new byte[signature?.Length ?? 0];
        if (!Convert.TryFromBase64String(signature ?? string.Empty, signatureBytes, out var length) || length == 0)
        {
            return false;
        }

        using var rsa = RSA.Create();

        return TryImportInto(rsa)
            && rsa.VerifyData(content, signatureBytes.AsSpan(0, length), HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1);
    }

    public override string ToString() => Pem;

    private bool TryImportInto(RSA rsa)
    {
        try
        {
            rsa.ImportFromPem(Pem);
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            return false;
        }
    }
}
