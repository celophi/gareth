namespace Gareth.Api.Web;

public static class WebEndpoints
{
    private const string NoticesPage =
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

    public static IEndpointRouteBuilder MapWebEndpoints(this IEndpointRouteBuilder app)
    {
        app.Map("/web/{**rest}", () => Results.Content(NoticesPage, "text/html; charset=utf-8")).WithName("WebPage").ExcludeFromDescription();
        app.MapGet("/favicon.ico", () => Results.NoContent()).WithName("WebFavicon").ExcludeFromDescription();

        return app;
    }
}
