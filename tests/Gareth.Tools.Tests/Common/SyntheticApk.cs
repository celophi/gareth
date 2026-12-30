using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Common;

public static class SyntheticApk
{
    public const int CodeOffset = 0x40;
    public const int DexOffset = 0x80;
    public const string ApiAddress = "https://api.example.invalid/";
    public const string MaintenanceAddress = "https://example.invalid/maintenance/0123456789abcdef";
    public const string AssetsAddress = "https://assets.example.invalid/assets/";
    public const string GglAddress = "https://ggl.example.invalid";
    public const string Version = "9.9.9 (1)";
    public const long BuildDate = 638162893252741220;

    public static readonly string StockKey = NewPublicKey();

    public static ClientPatchSet Patches { get; } = new(
        [new BytePatch("code_true", CodeOffset, "f30f1ef8fd7b01a9", "20008052c0035fd6", "Returns true.")],
        [new BytePatch("dex_skip", DexOffset, "38027301", "29007301", "Skips a check.")],
        [
            new LiteralTemplate("api", ApiAddress, LiteralTarget.Server, "The API."),
            new LiteralTemplate("maintenance", MaintenanceAddress, LiteralTarget.Maintenance, "The maintenance notice."),
            new LiteralTemplate("assets", AssetsAddress, LiteralTarget.Assets, "The CDN."),
            new LiteralTemplate("key", StockKey, LiteralTarget.ResponseKey, "The response key."),
            new LiteralTemplate("ggl", GglAddress, LiteralTarget.Server, "The GGL."),
        ],
        ClientPatches.Cleartext,
        ClientPatches.PackageQueries);

    public static byte[] Create() => Create(Entries());

    public static Dictionary<string, byte[]> Entries() => new()
    {
        [ClientPatches.ManifestEntry] = Fixtures.Manifest(),
        [ClientPatches.DexEntry] = Dex(),
        ["resources.arsc"] = Encoding.UTF8.GetBytes("resources, stored"),
        [ClientPatches.LibIl2CppEntry] = Code(),
        [ClientPatches.MetadataEntry] = Metadata(),
        [ClientPatches.BootConfigEntry] = Encoding.UTF8.GetBytes($"wait-for-native-debugger=0\n{BootConfig.BuildDateKey}={BuildDate}"),
        ["assets/bin/Data/other.bytes"] = Encoding.UTF8.GetBytes(new string('o', 3000)),
        [ClientPatches.SourceStampEntry] = Encoding.UTF8.GetBytes("a source stamp"),
    };

    public static byte[] Create(Dictionary<string, byte[]> entries)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, data) in entries)
            {
                var entry = archive.CreateEntry(name, name == "resources.arsc" ? CompressionLevel.NoCompression : CompressionLevel.Optimal);
                using var writer = entry.Open();
                writer.Write(data);
            }
        }

        return stream.ToArray();
    }

    public static string NewPublicKey()
    {
        using var rsa = RSA.Create(1024);
        return Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
    }

    private static byte[] Code()
    {
        var code = new byte[0x100];
        code.AsSpan().Fill(0x11);
        Convert.FromHexString("f30f1ef8fd7b01a9").CopyTo(code, CodeOffset);
        return code;
    }

    private static byte[] Dex()
    {
        var dex = new byte[0x100];
        Encoding.ASCII.GetBytes("dex\n035\0").CopyTo(dex, 0);
        dex.AsSpan(0x70).Fill(0x22);
        Convert.FromHexString("38027301").CopyTo(dex, DexOffset);
        DexHeader.Fix(dex);
        return dex;
    }

    private static byte[] Metadata()
    {
        var blob = Encoding.UTF8.GetBytes(string.Join("\0", "first literal", ApiAddress, MaintenanceAddress, AssetsAddress, StockKey, GglAddress, "last literal"));
        var metadata = new byte[64 + blob.Length + 16];
        BinaryPrimitives.WriteUInt32LittleEndian(metadata, 0xFAB11BAF);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(4), 27);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(16), 64);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(20), blob.Length);
        blob.CopyTo(metadata, 64);
        return metadata;
    }
}
