using System.Text.RegularExpressions;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.Cdn;

internal sealed partial class CdnFileProvider(string directory, string apkPackDirectory) : ICdnFileProvider
{
    private const string AndroidPrefix = "Android/";

    public CdnFile? Find(string relativePath) =>
        PlacesOf(relativePath).Select(FileAt).FirstOrDefault(file => file is not null);

    private IEnumerable<string?> PlacesOf(string relativePath)
    {
        yield return Inside(directory, relativePath);

        var match = PerLanguageCatalog().Match(relativePath);
        var shared = match.Success ? $"{match.Groups[1].Value}/{match.Groups[2].Value}" : relativePath;
        if (match.Success)
        {
            yield return Inside(directory, shared);
        }

        if (shared.StartsWith(AndroidPrefix, StringComparison.Ordinal))
        {
            yield return Inside(apkPackDirectory, shared[AndroidPrefix.Length..]);
        }
    }

    private static CdnFile? FileAt(string? path) =>
        path is not null && new FileInfo(path) is { Exists: true } file ? new CdnFile(path, file.Length) : null;

    private static string? Inside(string root, string relativePath)
    {
        var rootPath = Path.GetFullPath(root);
        var fullPath = Path.GetFullPath(Path.Combine(rootPath, relativePath));

        return fullPath.StartsWith(rootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? fullPath : null;
    }

    [GeneratedRegex(@"^(Android/[0-9a-f]{32})/[a-z]{2}(?:-[A-Za-z]+)?/([0-9a-f]{32}\.bundle)$")]
    private static partial Regex PerLanguageCatalog();
}
