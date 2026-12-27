using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Assets;

internal sealed class AssetService(ICdnFileProvider cdnFileProvider) : IAssetService
{
    public CdnFile Get(string relativePath) =>
        cdnFileProvider.Find(relativePath) ?? throw new GameException(GameErrorType.AssetNotFound, $"No game file is at {relativePath}.");
}
