using System.Globalization;
using Gareth.Api.Proxies;
using Gareth.Domain.Notices;
using Gareth.Domain.Providers;

namespace Gareth.Api.Limits;

public sealed class DownloadResult : IResult
{
    private readonly IResult _file;
    private readonly long _size;
    private readonly bool _isUploaded;

    private DownloadResult(IResult file, long size, bool isUploaded)
    {
        _file = file;
        _size = size;
        _isUploaded = isUploaded;
    }

    public static DownloadResult Of(CdnFile file) =>
        new(Results.File(file.Path, "application/octet-stream"), file.Size, isUploaded: false);

    public static DownloadResult Of(NoticeImage image) =>
        new(Results.File(image.Data, image.ContentType), image.Data.Length, isUploaded: true);

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var services = httpContext.RequestServices;
        var client = ClientAddress.Of(httpContext.Connection) ?? "unknown";
        if (services.GetRequiredService<AssetBudget>().TryTake(client, _size) is { } retryAfter)
        {
            services.GetRequiredService<ILogger<DownloadResult>>().LogWarning(
                "{Path} refused: {Client} is over the daily asset limit", httpContext.Request.Path, client);
            httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        if (_isUploaded)
        {
            httpContext.Response.Headers.XContentTypeOptions = "nosniff";
            httpContext.Response.Headers.CacheControl = "no-store";
        }

        await _file.ExecuteAsync(httpContext);
    }
}
