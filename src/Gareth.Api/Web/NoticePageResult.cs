using Gareth.Domain.Notices;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Gareth.Api.Web;

public sealed class NoticePageResult : IResult
{
    private const string ContentSecurityPolicy =
        "default-src 'none'; base-uri 'none'; form-action 'none'; frame-src 'none'; script-src 'none'; connect-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:";

    public static readonly NoticePageResult Empty = Of([]);

    private readonly IReadOnlyList<PublishedNotice> _notices;

    private NoticePageResult(IReadOnlyList<PublishedNotice> notices) => _notices = notices;

    public static NoticePageResult Of(IReadOnlyList<PublishedNotice> notices) => new(notices);

    public static NoticePageResult Of(PublishedNotice? notice) => notice is null ? Empty : Of([notice]);

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.Headers.ContentSecurityPolicy = ContentSecurityPolicy;
        httpContext.Response.Headers.XContentTypeOptions = "nosniff";
        httpContext.Response.Headers.CacheControl = "no-store";

        var page = new RazorComponentResult<NoticePage>(new Dictionary<string, object?> { [nameof(NoticePage.Notices)] = _notices });
        await page.ExecuteAsync(httpContext);
    }
}
