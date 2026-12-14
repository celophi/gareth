using System.Security.Cryptography;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Originals;

public sealed class OriginalsVerifier(IFileSystemProvider files, IReadOnlyList<KnownOriginal> knownOriginals)
{
    public async Task<OriginalsCheck> CheckAsync(string directory, CancellationToken cancellationToken)
    {
        var checkedFiles = new List<CheckedFile>();

        foreach (var path in files.FilesIn(directory))
        {
            checkedFiles.Add(new CheckedFile(Path.GetFileName(path), await IdentifyAsync(path, cancellationToken)));
        }

        return new OriginalsCheck(checkedFiles);
    }

    public async Task<KnownOriginal?> IdentifyAsync(string path, CancellationToken cancellationToken)
    {
        var size = files.SizeOf(path);
        if (!knownOriginals.Any(original => original.Size == size))
        {
            return null;
        }

        await using var stream = files.OpenRead(path);
        var sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken));

        return knownOriginals.FirstOrDefault(original => original.Size == size && original.Sha256 == sha256);
    }
}
