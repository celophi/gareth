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
}
