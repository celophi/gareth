namespace Gareth.Domain.Providers;

public interface ISigningKeyProvider
{
    string PublicKeyFingerprint { get; }
}
