using System.Security.Cryptography;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Originals;

public sealed class ApkFinder(IFileSystemProvider files, IReadOnlyList<KnownApk> knownApks)
{
    public static bool IsNamedLikeAnApk(string path) => path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase);

    public async Task<KnownApk?> IdentifyAsync(string path, CancellationToken cancellationToken)
    {
        var size = files.SizeOf(path);
        if (!knownApks.Any(known => known.Size == size))
        {
            return null;
        }

        await using var stream = files.OpenRead(path);
        var sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken));

        return knownApks.FirstOrDefault(known => known.Size == size && known.Sha256 == sha256);
    }

    public Task<SelectedApk> FindAsync(string? path, string originals, CancellationToken cancellationToken) =>
        path is null ? FindInAsync(originals, cancellationToken) : SelectAsync(path, cancellationToken);

    private async Task<SelectedApk> SelectAsync(string path, CancellationToken cancellationToken)
    {
        if (!files.FileExists(path))
        {
            throw new OriginalNotFoundException($"There is no file {Path.GetFullPath(path)}.");
        }

        return await IdentifyAsync(path, cancellationToken) is { } known
            ? new SelectedApk(path, known, IsSupported: true)
            : Unsupported(path);
    }

    private async Task<SelectedApk> FindInAsync(string originals, CancellationToken cancellationToken)
    {
        var candidates = files.DirectoryExists(originals) ? files.FilesIn(originals) : [];
        foreach (var path in candidates)
        {
            if (await IdentifyAsync(path, cancellationToken) is { } known)
            {
                return new SelectedApk(path, known, IsSupported: true);
            }
        }

        return candidates.Where(IsNamedLikeAnApk).ToList() switch
        {
            [] => throw new OriginalNotFoundException($"There is no APK in {Path.GetFullPath(originals)}. Run verify to see which one Gareth is built for."),
            [var only] => Unsupported(only),
            _ => throw new OriginalNotFoundException(
                $"There are several APKs in {Path.GetFullPath(originals)}, and none is the one Gareth is built for. Choose one to try with --apk."),
        };
    }

    private SelectedApk Unsupported(string path) => new(path, knownApks[^1], IsSupported: false);
}
