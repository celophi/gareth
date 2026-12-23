using System.Globalization;
using System.Text.RegularExpressions;
using Gareth.Api.Limits;
using Gareth.Api.Proxies;
using Gareth.Infrastructure.Providers.Cdn;
using Gareth.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Cdn;

public static class CdnEndpoints
{
    private static readonly Regex PerLanguageCatalog = new(
        @"^(Android/[0-9a-f]{32})/[a-z]{2}(?:-[A-Za-z]+)?/([0-9a-f]{32}\.bundle)$",
        RegexOptions.Compiled);

    public static IEndpointRouteBuilder MapCdnEndpoints(this IEndpointRouteBuilder app)
    {
        var configured = app.ServiceProvider.GetRequiredService<IOptions<CdnOptions>>().Value;
        var environment = app.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var options = configured with
        {
            Directory = ContentPaths.Resolve(environment, configured.Directory),
            ApkPackDirectory = ContentPaths.Resolve(environment, configured.ApkPackDirectory),
        };

        app.MapGet("/assets/{**relativePath}", (string relativePath, HttpContext context, AssetBudget budget, ICdnFileProvider cdnFileProvider, ILogger<CdnOptions> logger) =>
                Serve(relativePath, options, context, budget, cdnFileProvider, logger))
            .WithTags("Cdn")
            .WithName("CdnAsset");

        return app;
    }

    private static IResult Serve(
        string relativePath, CdnOptions options, HttpContext context, AssetBudget budget, ICdnFileProvider cdnFileProvider, ILogger logger)
    {
        var match = PerLanguageCatalog.Match(relativePath);
        if (match.Success && !Exists(cdnFileProvider, Inside(options.Directory, relativePath)))
        {
            relativePath = $"{match.Groups[1].Value}/{match.Groups[2].Value}";
        }

        var candidates = new List<string?> { Inside(options.Directory, relativePath) };
        if (relativePath.StartsWith("Android/", StringComparison.Ordinal))
        {
            candidates.Add(Inside(options.ApkPackDirectory, relativePath["Android/".Length..]));
        }

        var path = candidates.FirstOrDefault(candidate => Exists(cdnFileProvider, candidate));
        if (path is null)
        {
            return Results.NotFound();
        }

        var client = ClientAddress.Of(context.Connection) ?? "unknown";
        if (budget.TryTake(client, cdnFileProvider.SizeOf(path)) is { } retryAfter)
        {
            logger.LogWarning("Asset {Path} refused: {Client} is over the daily asset limit", relativePath, client);
            context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Results.File(path, "application/octet-stream");
    }

    private static bool Exists(ICdnFileProvider cdnFileProvider, string? path) => path is not null && cdnFileProvider.FileExists(path);

    private static string? Inside(string root, string relative)
    {
        var rootPath = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(rootPath, relative));

        return fullPath.StartsWith(rootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? fullPath
            : null;
    }
}
