using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.Signing;

public interface IResponseSigningProvider : ISigningKeyProvider
{
    string Sign(byte[] data);
}
