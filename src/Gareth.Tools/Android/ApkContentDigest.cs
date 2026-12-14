using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Gareth.Tools.Android;

public static class ApkContentDigest
{
    private const int ChunkSize = 1 << 20;
    private const byte ChunkPrefix = 0xa5;
    private const byte TopPrefix = 0x5a;

    public static byte[] Compute(Stream apk, long entriesLength, byte[] centralDirectory, byte[] endOfCentralDirectory, long signingBlockOffset)
    {
        var eocd = (byte[])endOfCentralDirectory.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(eocd.AsSpan(ZipLayout.CentralDirectoryOffsetField), checked((uint)signingBlockOffset));

        var chunkCount = ChunksIn(entriesLength) + ChunksIn(centralDirectory.Length) + ChunksIn(eocd.Length);
        using var top = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> prefix = stackalloc byte[5];
        prefix[0] = TopPrefix;
        BinaryPrimitives.WriteUInt32LittleEndian(prefix[1..], checked((uint)chunkCount));
        top.AppendData(prefix);

        var buffer = new byte[ChunkSize];
        apk.Seek(0, SeekOrigin.Begin);
        for (var remaining = entriesLength; remaining > 0;)
        {
            var length = (int)Math.Min(ChunkSize, remaining);
            apk.ReadExactly(buffer, 0, length);
            top.AppendData(ChunkDigest(buffer.AsSpan(0, length)));
            remaining -= length;
        }

        foreach (var section in new[] { centralDirectory, eocd })
        {
            for (var offset = 0; offset < section.Length; offset += ChunkSize)
            {
                top.AppendData(ChunkDigest(section.AsSpan(offset, Math.Min(ChunkSize, section.Length - offset))));
            }
        }

        return top.GetHashAndReset();
    }

    private static long ChunksIn(long length) => (length + ChunkSize - 1) / ChunkSize;

    private static byte[] ChunkDigest(ReadOnlySpan<byte> chunk)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> prefix = stackalloc byte[5];
        prefix[0] = ChunkPrefix;
        BinaryPrimitives.WriteUInt32LittleEndian(prefix[1..], (uint)chunk.Length);
        hash.AppendData(prefix);
        hash.AppendData(chunk);
        return hash.GetHashAndReset();
    }
}
