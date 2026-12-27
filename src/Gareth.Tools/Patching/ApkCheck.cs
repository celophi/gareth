using System.Security.Cryptography;
using System.Text;
using Gareth.Tools.Android;
using Gareth.Tools.Preparing;

namespace Gareth.Tools.Patching;

public static class ApkCheck
{
    private const int DexHeaderChecksumStart = 8;
    private const int DexHeaderSignatureEnd = 32;

    private static readonly HashSet<string> PatchedEntries =
    [
        ClientPatches.LibIl2CppEntry,
        ClientPatches.MetadataEntry,
        ClientPatches.BootConfigEntry,
        ClientPatches.DexEntry,
        ClientPatches.ManifestEntry,
    ];

    public static IReadOnlyList<string> Compare(Stream original, Stream patched, ClientPatchSet patches, PatchSettings settings, ApkSigningKey key,
        ServerDataSource? dataSource = null)
    {
        var errors = new List<string>();
        var before = new ZipReader(original);
        var after = new ZipReader(patched);

        if (settings.BingoTower == 1 && dataSource is null)
        {
            errors.Add("Tower 1 Bingo check needs a master bundle source for this APK version.");
        }

        CheckEntries(before, after, dataSource is not null && settings.BingoTower == 1 ? dataSource.MasterBundleEntry : null, errors);
        CheckBytes(before, after, ClientPatches.LibIl2CppEntry, patches.Code.Select(patch => (patch.Offset, patch.Length)), patches.Code, errors);

        var dex = after.Read(after.Entry(ClientPatches.DexEntry));
        CheckBytes(before, after, ClientPatches.DexEntry,
            patches.Dex.Select(patch => (patch.Offset, patch.Length)).Append((DexHeaderChecksumStart, DexHeaderSignatureEnd - DexHeaderChecksumStart)),
            patches.Dex, errors);
        if (!DexHeader.IsValid(dex))
        {
            errors.Add($"{ClientPatches.DexEntry}: the header checksum or signature is wrong.");
        }

        CheckLiterals(before, after, patches.LiteralsFor(settings), errors);
        CheckBootConfig(before, after, settings.BingoTower, errors);
        if (settings.BingoTower == 1 && dataSource is not null)
        {
            CheckBingoBundle(before, after, dataSource, errors);
        }
        CheckManifest(before, after, patches.ManifestFor(settings), errors);
        CheckSignature(patched, key, errors);

        return errors;
    }

    private static void CheckEntries(ZipReader before, ZipReader after, string? bingoBundleEntry, List<string> errors)
    {
        var expected = before.Entries.Where(entry => entry.Name != ClientPatches.SourceStampEntry).ToList();
        if (!after.Entries.Select(entry => entry.Name).SequenceEqual(expected.Select(entry => entry.Name)))
        {
            errors.Add("The patched APK does not have the original's entries, in the original's order, less the source stamp.");
            return;
        }

        foreach (var (original, patched) in expected.Zip(after.Entries))
        {
            if (!PatchedEntries.Contains(original.Name) && original.Name != bingoBundleEntry
                && (original.Crc32 != patched.Crc32 || original.Method != patched.Method || original.UncompressedSize != patched.UncompressedSize))
            {
                errors.Add($"{original.Name} changed, but no patch changes it.");
            }
        }
    }

    private static void CheckBytes(
        ZipReader before, ZipReader after, string entryName, IEnumerable<(int Offset, int Length)> allowed, IEnumerable<BytePatch> patches, List<string> errors)
    {
        var original = before.Read(before.Entry(entryName));
        var patched = after.Read(after.Entry(entryName));
        CheckChangedRanges(entryName, original, patched, allowed.ToList(), errors);

        foreach (var patch in patches)
        {
            if (!patched.AsSpan(patch.Offset, patch.Length).SequenceEqual(patch.Patched))
            {
                errors.Add($"{entryName}: {patch.Name} is not applied.");
            }
        }
    }

    private static void CheckLiterals(ZipReader before, ZipReader after, IReadOnlyList<LiteralPatch> literals, List<string> errors)
    {
        var original = before.Read(before.Entry(ClientPatches.MetadataEntry));
        var patched = after.Read(after.Entry(ClientPatches.MetadataEntry));
        var allowed = new List<(int Offset, int Length)>();

        foreach (var literal in literals)
        {
            var offset = MetadataLiterals.Find(original, literal);
            var replacement = Encoding.UTF8.GetBytes(literal.Patched);
            allowed.Add((offset, replacement.Length));
            if (!patched.AsSpan(offset, replacement.Length).SequenceEqual(replacement))
            {
                errors.Add($"{ClientPatches.MetadataEntry}: {literal.Name} is not applied.");
            }
        }

        CheckChangedRanges(ClientPatches.MetadataEntry, original, patched, allowed, errors);
    }

    private static void CheckBootConfig(ZipReader before, ZipReader after, int bingoTower, List<string> errors)
    {
        var original = before.Read(before.Entry(ClientPatches.BootConfigEntry));
        var patched = after.Read(after.Entry(ClientPatches.BootConfigEntry));
        var metadata = after.Read(after.Entry(ClientPatches.MetadataEntry));
        var expected = BootConfig.WithBuildDate(original, BootConfig.BuildDateFor(BootConfig.BuildDateOf(original), metadata, bingoTower));

        if (!patched.AsSpan().SequenceEqual(expected))
        {
            errors.Add($"{ClientPatches.BootConfigEntry}: it is not the original with the {BootConfig.BuildDateKey} the patched metadata gives.");
        }
    }

    private static void CheckBingoBundle(ZipReader before, ZipReader after, ServerDataSource source, List<string> errors)
    {
        try
        {
            var expected = BingoTowerClientPatch.Apply(before.Read(before.Entry(source.MasterBundleEntry)),
                before.Read(before.Entry(ClientPatches.MetadataEntry)), source);
            if (!after.Read(after.Entry(source.MasterBundleEntry)).AsSpan().SequenceEqual(expected))
            {
                errors.Add($"{source.MasterBundleEntry}: it is not the original with the Tower 1 Bingo patch.");
            }
        }
        catch (InvalidDataException exception)
        {
            errors.Add($"{source.MasterBundleEntry}: {exception.Message}");
        }
    }

    private static void CheckManifest(ZipReader before, ZipReader after, ManifestAttributePatch? cleartext, List<string> errors)
    {
        if (cleartext is null)
        {
            if (!before.Read(before.Entry(ClientPatches.ManifestEntry)).AsSpan().SequenceEqual(after.Read(after.Entry(ClientPatches.ManifestEntry))))
            {
                errors.Add($"{ClientPatches.ManifestEntry}: changed, but an https:// address needs no manifest patch.");
            }

            return;
        }

        var original = AndroidBinaryXml.Parse(before.Read(before.Entry(ClientPatches.ManifestEntry))).Elements();
        var patched = AndroidBinaryXml.Parse(after.Read(after.Entry(ClientPatches.ManifestEntry))).Elements();
        var added = new BinaryXmlAttributeEntry(
            ApkPatcher.AndroidNamespace, cleartext.Attribute, cleartext.ResourceId, AndroidBinaryXml.TypeBoolean, cleartext.Value ? "0xffffffff" : "0x00000000");

        if (original.Count != patched.Count)
        {
            errors.Add($"{ClientPatches.ManifestEntry}: the number of elements changed.");
            return;
        }

        foreach (var (element, patchedElement) in original.Zip(patched))
        {
            var expected = element.Name == cleartext.Element
                ? element.Attributes.Where(attribute => attribute.ResourceId != cleartext.ResourceId).Append(added).OrderBy(attribute => attribute.ToString(), StringComparer.Ordinal)
                : element.Attributes.OrderBy(attribute => attribute.ToString(), StringComparer.Ordinal);
            if (patchedElement.Name != element.Name
                || !patchedElement.Attributes.OrderBy(attribute => attribute.ToString(), StringComparer.Ordinal).SequenceEqual(expected))
            {
                errors.Add($"{ClientPatches.ManifestEntry}: <{element.Name}> changed in a way the cleartext patch does not explain.");
            }
        }
    }

    private static void CheckSignature(Stream patched, ApkSigningKey key, List<string> errors)
    {
        try
        {
            using var certificate = ApkSignatureVerifier.Verify(patched);
            if (!certificate.RawData.AsSpan().SequenceEqual(key.Certificate.RawData))
            {
                errors.Add("The APK is signed, but not with the APK signing key.");
            }
        }
        catch (CryptographicException exception)
        {
            errors.Add($"The APK signature does not verify: {exception.Message}");
        }
    }

    private static void CheckChangedRanges(string entryName, byte[] original, byte[] patched, List<(int Offset, int Length)> allowed, List<string> errors)
    {
        if (original.Length != patched.Length)
        {
            errors.Add($"{entryName}: the size changed from {original.Length} to {patched.Length} bytes.");
            return;
        }

        for (var index = original.AsSpan().CommonPrefixLength(patched); index < original.Length;)
        {
            if (!allowed.Any(range => index >= range.Offset && index < range.Offset + range.Length))
            {
                errors.Add($"{entryName}: byte 0x{index:x} changed, but no patch changes it.");
                return;
            }

            index++;
            index += original.AsSpan(index).CommonPrefixLength(patched.AsSpan(index));
        }
    }
}
