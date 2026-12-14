namespace Gareth.Tools.Originals;

public sealed record OriginalsCheck(IReadOnlyList<CheckedFile> Files)
{
    public IReadOnlyList<string> CompleteVersions =>
        Files
            .Select(file => file.Match)
            .OfType<KnownOriginal>()
            .GroupBy(original => original.Version)
            .Where(version => version.Any(original => original.Kind == OriginalKind.Apk)
                && version.Any(original => original.Kind == OriginalKind.DeviceData))
            .Select(version => version.Key)
            .Order(StringComparer.Ordinal)
            .ToList();
}
