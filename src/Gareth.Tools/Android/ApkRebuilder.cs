namespace Gareth.Tools.Android;

public static class ApkRebuilder
{
    public static void Rebuild(
        ZipReader source,
        IReadOnlyDictionary<string, byte[]> replacements,
        IReadOnlySet<string> removals,
        Stream output,
        ApkSigningKey key)
    {
        var missing = replacements.Keys.Concat(removals).Where(name => source.Entries.All(entry => entry.Name != name)).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidDataException($"The APK has no entry {string.Join(", ", missing)}.");
        }

        var writer = new ZipWriter(output);
        foreach (var entry in source.Entries)
        {
            if (removals.Contains(entry.Name))
            {
                continue;
            }

            if (replacements.TryGetValue(entry.Name, out var data))
            {
                writer.AddEntry(entry, data);
            }
            else
            {
                writer.CopyEntry(entry, stream => source.CopyRaw(entry, stream));
            }
        }

        var entriesLength = writer.FinishEntries();
        var centralDirectory = writer.CentralDirectory();
        var endOfCentralDirectory = writer.EndOfCentralDirectory(entriesLength, centralDirectory.Length);
        ApkSignatureSchemeV2.Sign(output, entriesLength, centralDirectory, endOfCentralDirectory, key);
    }
}
