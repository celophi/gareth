using System.Security.Cryptography;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Originals;

public sealed class ApkFinder(IFileSystemProvider files, IReadOnlyList<KnownApk> knownApks)
{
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

    public Task<(string Path, KnownApk Apk)> FindAsync(string? path, string originals, CancellationToken cancellationToken) =>
        path is null ? FindInAsync(originals, cancellationToken) : CheckAsync(path, cancellationToken);

    private async Task<(string Path, KnownApk Apk)> CheckAsync(string path, CancellationToken cancellationToken)
    {
        if (!files.FileExists(path))
        {
            throw new OriginalNotFoundException($"There is no file {Path.GetFullPath(path)}.");
        }

        return await IdentifyAsync(path, cancellationToken) is { } known
            ? (path, known)
            : throw new OriginalNotFoundException($"{Path.GetFullPath(path)} is not a supported APK. Run verify to see the supported versions.");
    }

    private async Task<(string Path, KnownApk Apk)> FindInAsync(string originals, CancellationToken cancellationToken)
    {
        if (files.DirectoryExists(originals))
        {
            foreach (var path in files.FilesIn(originals))
            {
                if (await IdentifyAsync(path, cancellationToken) is { } known)
                {
                    return (path, known);
                }
            }
        }

        throw new OriginalNotFoundException($"There is no supported APK in {Path.GetFullPath(originals)}. Run verify to see the supported versions.");
    }
}
