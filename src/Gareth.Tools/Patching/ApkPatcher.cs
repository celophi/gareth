using Gareth.Tools.Android;
using Gareth.Tools.Preparing;

namespace Gareth.Tools.Patching;

public static class ApkPatcher
{
    public const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

    public static void Patch(Stream original, Stream output, ClientPatchSet patches, PatchSettings settings, ApkSigningKey key,
        ServerDataSource? dataSource = null)
    {
        var reader = new ZipReader(original);

        var code = reader.Read(reader.Entry(ClientPatches.LibIl2CppEntry));
        BytePatcher.Apply(code, patches.Code, ClientPatches.LibIl2CppEntry);

        var metadata = reader.Read(reader.Entry(ClientPatches.MetadataEntry));
        MetadataLiterals.Apply(metadata, patches.LiteralsFor(settings));

        var bootConfig = reader.Read(reader.Entry(ClientPatches.BootConfigEntry));
        bootConfig = BootConfig.WithBuildDate(bootConfig, BootConfig.BuildDateFor(BootConfig.BuildDateOf(bootConfig), metadata, settings.BingoTower));

        var dex = reader.Read(reader.Entry(ClientPatches.DexEntry));
        BytePatcher.Apply(dex, patches.Dex, ClientPatches.DexEntry);
        DexHeader.Fix(dex);

        var replacements = new Dictionary<string, byte[]>
        {
            [ClientPatches.LibIl2CppEntry] = code,
            [ClientPatches.MetadataEntry] = metadata,
            [ClientPatches.BootConfigEntry] = bootConfig,
            [ClientPatches.DexEntry] = dex,
        };
        if (settings.BingoTower == 1)
        {
            var source = dataSource ?? throw new InvalidDataException("Tower 1 Bingo needs a master bundle source for this APK version.");
            replacements[source.MasterBundleEntry] = BingoTowerClientPatch.Apply(reader.Read(reader.Entry(source.MasterBundleEntry)),
                reader.Read(reader.Entry(ClientPatches.MetadataEntry)), source);
        }
        if (patches.ManifestFor(settings) is { } cleartext)
        {
            var manifest = AndroidBinaryXml.Parse(reader.Read(reader.Entry(ClientPatches.ManifestEntry)));
            manifest.SetBooleanAttribute(cleartext.Element, AndroidNamespace, cleartext.Attribute, cleartext.ResourceId, cleartext.Value);
            replacements[ClientPatches.ManifestEntry] = manifest.ToBytes();
        }

        var removals = reader.Entries.Any(entry => entry.Name == ClientPatches.SourceStampEntry)
            ? new HashSet<string> { ClientPatches.SourceStampEntry }
            : [];

        ApkRebuilder.Rebuild(
            reader,
            replacements,
            removals,
            output,
            key);
    }
}
