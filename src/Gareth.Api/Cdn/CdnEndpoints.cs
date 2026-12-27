using Gareth.Api.Limits;
using Gareth.Application.Assets;

namespace Gareth.Api.Cdn;

public static class CdnEndpoints
{
    public static IEndpointRouteBuilder MapCdnEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/assets/{**relativePath}", GetAsset)
            .WithTags("Cdn")
            .WithName("CdnAsset");

        return app;
    }

    private static DownloadResult GetAsset(string relativePath, IAssetService assetService) =>
        DownloadResult.Of(assetService.Get(relativePath));
}
