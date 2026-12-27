using System.Buffers.Binary;
using System.Text;

namespace Gareth.Tools.Tests.Common;

public static class SyntheticBundle
{
    public const int Uncompressed = 0x40;
    public const int Lz4 = 0x43;
    public const int UncompressedInfoAtEnd = 0xc0;
    private const int TextAssetClass = 49;
    private const int MonoBehaviourClass = 114;
    private const int AssetBundleClass = 142;

    public static byte[] Create(IReadOnlyDictionary<string, byte[]> textAssets, int flags = Lz4, bool typeTree = true) =>
        Wrap(SerializedFile(textAssets, typeTree), flags);

    public static byte[] Wrap(byte[] file, int flags, string signature = "UnityFS")
    {
        var compressed = Compress(file, flags);
        var info = new MemoryStream();
        info.Write(new byte[16]);
        BigEndian32(info, 1);
        BigEndian32(info, file.Length);
        BigEndian32(info, compressed.Length);
        info.Write([0, (byte)(flags & 0x3f)]);
        BigEndian32(info, 1);
        BigEndian64(info, 0);
        BigEndian64(info, file.Length);
        BigEndian32(info, 4);
        Text(info, "CAB-synthetic");
        var compressedInfo = Compress(info.ToArray(), flags);

        var bundle = new MemoryStream();
        Text(bundle, signature);
        BigEndian32(bundle, 7);
        Text(bundle, "5.x.x");
        Text(bundle, "2020.3.13f1");
        var lengthPosition = (int)bundle.Length;
        BigEndian64(bundle, 0);
        BigEndian32(bundle, compressedInfo.Length);
        BigEndian32(bundle, (int)info.Length);
        BigEndian32(bundle, flags);
        Align(bundle, 16);
        var infoAtEnd = (flags & 0x80) != 0;
        bundle.Write(infoAtEnd ? compressed : compressedInfo);
        bundle.Write(infoAtEnd ? compressedInfo : compressed);
        var contents = bundle.ToArray();
        BinaryPrimitives.WriteInt64BigEndian(contents.AsSpan(lengthPosition), contents.Length);
        return contents;
    }

    public static byte[] SerializedFile(IReadOnlyDictionary<string, byte[]> textAssets, bool typeTree = true)
    {
        var assets = textAssets.Select((asset, index) => (Path: asset.Key, PathId: index + 100L,
            Data: TextAsset(Path.GetFileNameWithoutExtension(asset.Key), asset.Value))).ToList();
        var objects = assets.Select(asset => (asset.PathId, Type: 2, asset.Data))
            .Prepend((PathId: 1L, Type: 1, Data: Manifest(assets.Select(asset => (asset.Path, asset.PathId)).ToList())))
            .ToList();

        var data = new MemoryStream();
        var metadata = new MemoryStream();
        Text(metadata, "2020.3.13f1");
        LittleEndian32(metadata, 13);
        metadata.WriteByte(typeTree ? (byte)1 : (byte)0);
        LittleEndian32(metadata, 3);
        foreach (var classId in new[] { MonoBehaviourClass, AssetBundleClass, TextAssetClass })
        {
            LittleEndian32(metadata, classId);
            metadata.Write(new byte[3]);
            metadata.Write(new byte[classId == MonoBehaviourClass ? 32 : 16]);
            if (typeTree)
            {
                LittleEndian32(metadata, 2);
                LittleEndian32(metadata, 5);
                metadata.Write(new byte[(2 * 32) + 5]);
                LittleEndian32(metadata, 1);
                LittleEndian32(metadata, 0);
            }
        }

        LittleEndian32(metadata, objects.Count);
        foreach (var (pathId, type, contents) in objects)
        {
            Align(metadata, 4);
            Align(data, 8);
            LittleEndian64(metadata, pathId);
            LittleEndian64(metadata, data.Length);
            LittleEndian32(metadata, contents.Length);
            LittleEndian32(metadata, type);
            data.Write(contents);
        }

        const int headerLength = 48;
        var dataOffset = headerLength + metadata.Length;
        var file = new MemoryStream();
        file.Write(new byte[8]);
        BigEndian32(file, 22);
        file.Write(new byte[8]);
        BigEndian32(file, (int)metadata.Length);
        BigEndian64(file, dataOffset + data.Length);
        BigEndian64(file, dataOffset);
        BigEndian64(file, 0);
        file.Write(metadata.ToArray());
        file.Write(data.ToArray());
        return file.ToArray();
    }

    private static byte[] Manifest(IReadOnlyList<(string Path, long PathId)> assets)
    {
        var manifest = new MemoryStream();
        Bytes(manifest, Encoding.UTF8.GetBytes("synthetic"));
        LittleEndian32(manifest, assets.Count);
        foreach (var (_, pathId) in assets)
        {
            LittleEndian32(manifest, 0);
            LittleEndian64(manifest, pathId);
        }

        LittleEndian32(manifest, assets.Count);
        foreach (var (path, pathId) in assets)
        {
            Bytes(manifest, Encoding.UTF8.GetBytes(path));
            manifest.Write(new byte[12]);
            LittleEndian64(manifest, pathId);
        }

        return manifest.ToArray();
    }

    private static byte[] TextAsset(string name, byte[] contents)
    {
        var asset = new MemoryStream();
        Bytes(asset, Encoding.UTF8.GetBytes(name));
        Bytes(asset, contents);
        return asset.ToArray();
    }

    private static byte[] Compress(byte[] data, int flags)
    {
        if ((flags & 0x3f) != 3)
        {
            return data;
        }

        var block = new List<byte> { (byte)(Math.Min(data.Length, 15) << 4) };
        if (data.Length >= 15)
        {
            var remaining = data.Length - 15;
            for (; remaining >= byte.MaxValue; remaining -= byte.MaxValue)
            {
                block.Add(byte.MaxValue);
            }

            block.Add((byte)remaining);
        }

        return [.. block, .. data];
    }

    private static void Bytes(MemoryStream stream, byte[] bytes)
    {
        LittleEndian32(stream, bytes.Length);
        stream.Write(bytes);
        Align(stream, 4);
    }

    private static void Text(MemoryStream stream, string text)
    {
        stream.Write(Encoding.UTF8.GetBytes(text));
        stream.WriteByte(0);
    }

    private static void Align(MemoryStream stream, int alignment) =>
        stream.Write(new byte[(alignment - (stream.Length % alignment)) % alignment]);

    private static void LittleEndian32(MemoryStream stream, int value) => stream.Write(BitConverter.GetBytes(value));

    private static void LittleEndian64(MemoryStream stream, long value) => stream.Write(BitConverter.GetBytes(value));

    private static void BigEndian32(MemoryStream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        stream.Write(bytes);
    }

    private static void BigEndian64(MemoryStream stream, long value)
    {
        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(bytes, value);
        stream.Write(bytes);
    }
}
