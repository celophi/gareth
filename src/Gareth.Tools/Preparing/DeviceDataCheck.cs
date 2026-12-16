namespace Gareth.Tools.Preparing;

public sealed record DeviceDataCheck(IReadOnlyList<CdnFile> Files, IReadOnlyList<string> Missing, IReadOnlyList<string> Damaged)
{
    public bool IsComplete => Missing.Count == 0 && Damaged.Count == 0;

    public string Describe() => IsComplete
        ? $"all {Files.Count} files"
        : $"{Missing.Count} missing and {Damaged.Count} damaged files, such as {Missing.Concat(Damaged).First()}";
}
