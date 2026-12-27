using System.Buffers.Binary;

namespace Gareth.Tools.Unity;

public static class UnityBundle
{
    private const string Signature = "UnityFS";
    private const int SupportedVersion = 7;
    private const int HeaderAlignment = 16;
    private const int BlocksInfoHashLength = 16;
    private const int CompressionMask = 0x3f;
    private const int BlocksInfoAtEnd = 0x80;
    private const int LengthSearchLimit = 128;

    public static long? ReadLength(Stream bundle)
    {
        var start = new byte[LengthSearchLimit];
        var read = bundle.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        try
        {
            return ReadLength(new UnityReader(start[..read], bigEndian: true));
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    public static IReadOnlyDictionary<string, byte[]> ReadFiles(byte[] bundle)
    {
        var reader = new UnityReader(bundle, bigEndian: true);
        _ = ReadLength(reader);
        var compressedInfoLength = reader.Int32();
        var infoLength = reader.Int32();
        var flags = reader.Int32();
        reader.Align(HeaderAlignment);

        var dataStart = reader.Position;
        if ((flags & BlocksInfoAtEnd) != 0)
        {
            reader.MoveTo(bundle.Length - (long)compressedInfoLength);
        }

        var info = new UnityReader(Decompress(reader.Bytes(compressedInfoLength), infoLength, flags), bigEndian: true);
        if ((flags & BlocksInfoAtEnd) != 0)
        {
            reader.MoveTo(dataStart);
        }

        info.Skip(BlocksInfoHashLength);
        return SplitFiles(info, ReadBlocks(reader, info));
    }

    public static byte[] ReplaceFiles(byte[] bundle, IReadOnlyDictionary<string, Func<byte[], byte[]>> replacements)
    {
        var reader = new UnityReader(bundle, bigEndian: true);
        _ = ReadLength(reader);
        var headerLength = reader.Position;
        var compressedInfoLength = reader.Int32();
        var infoLength = reader.Int32();
        var flags = reader.Int32();
        reader.Align(HeaderAlignment);
        var infoAtEnd = (flags & BlocksInfoAtEnd) != 0;
        var dataStart = reader.Position + (infoAtEnd ? 0 : compressedInfoLength);
        reader.MoveTo(infoAtEnd ? bundle.Length - (long)compressedInfoLength : reader.Position);
        var infoBytes = Decompress(reader.Bytes(compressedInfoLength), infoLength, flags);
        var info = new UnityReader(infoBytes, bigEndian: true);
        info.Skip(BlocksInfoHashLength);
        reader.MoveTo(dataStart);
        var data = ReadBlocks(reader, info);

        var remaining = replacements.Keys.ToHashSet(StringComparer.Ordinal);
        var count = info.Int32();
        for (var index = 0; index < count; index++)
        {
            var offset = checked((int)info.Int64());
            var length = checked((int)info.Int64());
            _ = info.Int32();
            var path = info.NullTerminatedText();
            if (!replacements.TryGetValue(path, out var replace))
            {
                continue;
            }

            if (!remaining.Remove(path))
            {
                throw new InvalidDataException($"The bundle contains more than one {path} file.");
            }

            var original = data.AsSpan(offset, length).ToArray();
            var updated = replace(original);
            if (updated.Length != length)
            {
                throw new InvalidDataException($"The {path} bundle file changed length.");
            }

            updated.CopyTo(data, offset);
        }

        if (remaining.Count != 0)
        {
            throw new InvalidDataException($"The bundle has no file {remaining.Order(StringComparer.Ordinal).First()}.");
        }

        var blockCount = BinaryPrimitives.ReadInt32BigEndian(infoBytes.AsSpan(BlocksInfoHashLength));
        for (var index = 0; index < blockCount; index++)
        {
            var descriptor = BlocksInfoHashLength + sizeof(int) + index * (sizeof(int) * 2 + sizeof(short));
            var length = BinaryPrimitives.ReadInt32BigEndian(infoBytes.AsSpan(descriptor));
            BinaryPrimitives.WriteInt32BigEndian(infoBytes.AsSpan(descriptor + sizeof(int)), length);
            BinaryPrimitives.WriteInt16BigEndian(infoBytes.AsSpan(descriptor + sizeof(int) * 2), 0);
        }

        using var output = new MemoryStream();
        output.Write(bundle.AsSpan(0, headerLength));
        WriteInt32(output, infoBytes.Length);
        WriteInt32(output, infoBytes.Length);
        WriteInt32(output, flags & ~(CompressionMask | BlocksInfoAtEnd));
        output.Write(new byte[(HeaderAlignment - output.Position % HeaderAlignment) % HeaderAlignment]);
        output.Write(infoBytes);
        output.Write(data);
        var result = output.ToArray();
        BinaryPrimitives.WriteInt64BigEndian(result.AsSpan(headerLength - sizeof(long)), result.Length);
        return result;
    }

    private static long ReadLength(UnityReader reader)
    {
        if (reader.NullTerminatedText() != Signature || reader.Int32() != SupportedVersion)
        {
            throw new InvalidDataException($"The file is not a {Signature} bundle of version {SupportedVersion}.");
        }

        _ = reader.NullTerminatedText();
        _ = reader.NullTerminatedText();
        return reader.Int64();
    }

    private static byte[] ReadBlocks(UnityReader reader, UnityReader info)
    {
        using var data = new MemoryStream();
        var count = info.Int32();
        for (var index = 0; index < count; index++)
        {
            var length = info.Int32();
            var compressedLength = info.Int32();
            var flags = info.Int16();
            data.Write(Decompress(reader.Bytes(compressedLength), length, flags));
        }

        return data.ToArray();
    }

    private static Dictionary<string, byte[]> SplitFiles(UnityReader info, byte[] data)
    {
        var contents = new UnityReader(data, bigEndian: true);
        var files = new Dictionary<string, byte[]>();
        var count = info.Int32();
        for (var index = 0; index < count; index++)
        {
            contents.MoveTo(info.Int64());
            var length = checked((int)info.Int64());
            _ = info.Int32();
            files.Add(info.NullTerminatedText(), contents.Bytes(length).ToArray());
        }

        return files;
    }

    private static byte[] Decompress(ReadOnlySpan<byte> data, int length, int flags) => (flags & CompressionMask) switch
    {
        0 => data.ToArray(),
        2 or 3 => Lz4Block.Decompress(data, length),
        var compression => throw new InvalidDataException($"The bundle uses compression type {compression}, which is not supported."),
    };

    private static void WriteInt32(Stream output, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        output.Write(bytes);
    }
}
