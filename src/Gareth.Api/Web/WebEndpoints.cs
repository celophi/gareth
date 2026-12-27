using Gareth.Api.Limits;
using Gareth.Application.Notices;

namespace Gareth.Api.Web;

public static class WebEndpoints
{
    public static PathString Prefix { get; } = "/web";

    public static IEndpointRouteBuilder MapWebEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/web/announcement", ListAsync).WithName("WebAnnouncements").ExcludeFromDescription();
        app.MapGet("/web/notice", ListAsync).WithName("WebNotices").ExcludeFromDescription();
        app.MapGet("/web/notice/detail/{id}", DetailAsync).WithName("WebNoticeDetail").ExcludeFromDescription();
        app.MapGet("/web/notice/image/{noticeId}/{imageId}", ImageAsync).WithName("WebNoticeImage").ExcludeFromDescription();
        app.Map("/web/{**rest}", Fallback).WithName("WebPage").ExcludeFromDescription();
        app.MapGet("/favicon.ico", () => Results.NoContent()).WithName("WebFavicon").ExcludeFromDescription();
        return app;
    }

    private static async Task<NoticePageResult> ListAsync(INoticeService noticeService, CancellationToken cancellationToken) =>
        NoticePageResult.Of(await noticeService.ListActiveAsync(cancellationToken));

    private static async Task<NoticePageResult> DetailAsync(string id, INoticeService noticeService, CancellationToken cancellationToken) =>
        NoticePageResult.Of(await noticeService.FindActiveAsync(id, cancellationToken));

    private static async Task<DownloadResult> ImageAsync(
        string noticeId, string imageId, INoticeService noticeService, CancellationToken cancellationToken) =>
        DownloadResult.Of(await noticeService.GetActiveImageAsync(noticeId, imageId, cancellationToken));

    private static NoticePageResult Fallback() => NoticePageResult.Empty;
}
