using Gareth.Domain.Providers;

namespace Gareth.Application.Assets;

public interface IAssetService
{
    CdnFile Get(string relativePath);
}
