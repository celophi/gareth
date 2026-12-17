using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Gareth.Api.Cdn;

public static class CdnEndpoints
{
    private static readonly Regex PerLanguageCatalog = new(
        @"^(Android/[0-9a-f]{32})/[a-z]{2}(?:-[A-Za-z]+)?/([0-9a-f]{32}\.bundle)$",
        RegexOptions.Compiled);

    public static IEndpointRouteBuilder MapCdnEndpoints(
        this IEndpointRouteBuilder app,
        IConfiguration configuration,
        string contentRootPath)
    {
        var options = new CdnOptions
        {
            Directory = Resolve(configuration[$"{CdnOptions.Section}:Directory"] ?? CdnOptions.DefaultDirectory, contentRootPath),
            ApkPackDirectory = Resolve(
                configuration[$"{CdnOptions.Section}:ApkPackDirectory"] ?? CdnOptions.DefaultApkPackDirectory,
                contentRootPath),
        };

        app.MapGet("/assets/{**relativePath}", (string relativePath) => Serve(relativePath, options))
            .WithTags("Cdn")
            .WithName("CdnAsset");

        return app;
    }

    private static string Resolve(string path, string contentRootPath) =>
        Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(contentRootPath, path));

    [SuppressMessage("Testability", "BSP0006:Use a provider for the clock, randomness, new GUIDs and files",
        Justification = "The CDN serves the game's asset files straight from disk, and its tests give it a temporary directory.")]
    private static IResult Serve(string relativePath, CdnOptions options)
    {
        var match = PerLanguageCatalog.Match(relativePath);
        if (match.Success && !File.Exists(Inside(options.Directory, relativePath)))
        {
            relativePath = $"{match.Groups[1].Value}/{match.Groups[2].Value}";
        }

        var candidates = new List<string?> { Inside(options.Directory, relativePath) };
        if (relativePath.StartsWith("Android/", StringComparison.Ordinal))
        {
            candidates.Add(Inside(options.ApkPackDirectory, relativePath["Android/".Length..]));
        }

        var path = candidates.FirstOrDefault(candidate => candidate is not null && File.Exists(candidate));
        if (path is null)
        {
            return Results.NotFound();
        }

        return Results.File(path, "application/octet-stream");
    }

    private static string? Inside(string root, string relative)
    {
        var rootPath = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(rootPath, relative));

        return fullPath.StartsWith(rootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? fullPath
            : null;
    }
}
