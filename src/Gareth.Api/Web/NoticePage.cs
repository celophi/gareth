using System.Net;
using System.Text;
using Gareth.Domain.Notices;

namespace Gareth.Api.Web;

public sealed class NoticePage : IResult
{
    private const string NoNoticesPage =
        """
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <link rel="icon" href="data:,">
        <title>Notices</title>
        <style>
        html,body{margin:0;height:100%}
        body{background:#2a1d12;color:#4a3320;font-family:sans-serif;display:flex;align-items:center;justify-content:center}
        main{background:#d8bd92;border:3px solid #8a6238;border-radius:6px;box-shadow:0 0 0 2px #3b2714,0 6px 24px #0008;padding:2em 2.5em;max-width:32em;margin:1em;text-align:center}
        h1{margin:0 0 .6em;font-size:1.4em;color:#fff;background:#6b4a2b;border-radius:4px;padding:.3em .8em;text-shadow:0 1px 2px #000}
        p{margin:0;line-height:1.5}
        </style>
        </head>
        <body>
        <main>
        <h1>Notices</h1>
        <p>No notices on this server.</p>
        </main>
        </body>
        </html>
        """;

    private const string PageStart =
        """
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <link rel="icon" href="data:,">
        <title>Notices</title>
        <style>
        *{box-sizing:border-box}
        body{margin:0;background:#2a1d12;color:#4a3320;font:16px/1.5 sans-serif}
        main{max-width:48rem;margin:1rem auto;padding:0 1rem}
        article{background:#d8bd92;border:3px solid #8a6238;border-radius:6px;box-shadow:0 0 0 2px #3b2714,0 6px 24px #0008;margin-bottom:1.25rem;padding:1rem 1.4rem;overflow-wrap:anywhere}
        h1{margin:0 0 .8rem;background:#6b4a2b;border-radius:4px;color:#fff;padding:.35rem .8rem;text-shadow:0 1px 2px #000;font-size:1.4rem}
        h1 a{color:inherit;text-decoration:none}
        h1 a:hover{text-decoration:underline}
        .notice-body img{max-width:100%;height:auto}
        .notice-body table{border-collapse:collapse;max-width:100%}
        .notice-body td,.notice-body th{border:1px solid #8a6238;padding:.3rem}
        .notice-body pre{white-space:pre-wrap;overflow-wrap:anywhere}
        .notice-body a{color:#4b2611}
        </style>
        </head>
        <body><main>
        """;

    private const string PageEnd = "</main></body></html>";

    private const string ContentSecurityPolicy =
        "default-src 'none'; base-uri 'none'; form-action 'none'; frame-src 'none'; script-src 'none'; connect-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:";

    public static readonly NoticePage Empty = new(NoNoticesPage);

    private readonly string _html;

    private NoticePage(string html) => _html = html;

    public static NoticePage Of(IReadOnlyList<Notice> notices)
    {
        if (notices.Count == 0)
        {
            return Empty;
        }

        var html = new StringBuilder(PageStart);
        foreach (var notice in notices)
        {
            html.Append("<article><h1><a href=\"/web/notice/detail/")
                .Append(Uri.EscapeDataString(notice.Id)).Append("\">").Append(WebUtility.HtmlEncode(notice.Title))
                .Append("</a></h1><div class=\"notice-body\">")
                .Append(notice.Html).Append("</div></article>");
        }

        return new NoticePage(html.Append(PageEnd).ToString());
    }

    public static NoticePage Of(Notice? notice) => notice is null ? Empty : Of([notice]);

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.Headers.ContentSecurityPolicy = ContentSecurityPolicy;
        httpContext.Response.Headers.XContentTypeOptions = "nosniff";
        httpContext.Response.Headers.CacheControl = "no-store";
        await Results.Content(_html, "text/html; charset=utf-8").ExecuteAsync(httpContext);
    }
}
