namespace Gareth.Infrastructure.Providers.Signing;

public interface IResponseSigningProvider
{
    string PublicKeyFingerprint { get; }

    string Sign(byte[] data);
}
