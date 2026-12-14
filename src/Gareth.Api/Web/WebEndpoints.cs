namespace Gareth.Api.Web;

public static class WebEndpoints
{
    public static IEndpointRouteBuilder MapWebEndpoints(this IEndpointRouteBuilder app)
    {
        app.Map("/web/{**rest}", () => Results.Content(
            """
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Echoes of Mana</title>
            <style>body{background:#101018;color:#eee;font-family:sans-serif;text-align:center;padding-top:20vh}</style>
            </head>
            <body><h1>Notices</h1><p>No notices on this server.</p></body>
            </html>
            """,
            "text/html; charset=utf-8")).ExcludeFromDescription();

        return app;
    }
}
