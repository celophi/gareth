using System.Buffers.Binary;
using System.Text;

namespace Gareth.Tools.Android;

public static class ApkSignatureSchemeV2
{
    public const uint BlockId = 0x7109871a;
    public const uint RsaPkcs1Sha256 = 0x0103;
    public static readonly byte[] Magic = Encoding.ASCII.GetBytes("APK Sig Block 42");

    public static void Sign(Stream apk, long entriesLength, byte[] centralDirectory, byte[] endOfCentralDirectory, ApkSigningKey key)
    {
        var digest = ApkContentDigest.Compute(apk, entriesLength, centralDirectory, endOfCentralDirectory, entriesLength);

        var signedData = Concat(
            LengthPrefixed(LengthPrefixed(Concat(UInt32(RsaPkcs1Sha256), LengthPrefixed(digest)))),
            LengthPrefixed(LengthPrefixed(key.Certificate.RawData)),
            LengthPrefixed([]));
        var signer = Concat(
            LengthPrefixed(signedData),
            LengthPrefixed(LengthPrefixed(Concat(UInt32(RsaPkcs1Sha256), LengthPrefixed(key.Sign(signedData))))),
            LengthPrefixed(key.PublicKey));
        var block = SigningBlock(BlockId, LengthPrefixed(LengthPrefixed(signer)));

        var eocd = (byte[])endOfCentralDirectory.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(
            eocd.AsSpan(ZipLayout.CentralDirectoryOffsetField), checked((uint)(entriesLength + block.Length)));

        apk.Seek(entriesLength, SeekOrigin.Begin);
        apk.Write(block);
        apk.Write(centralDirectory);
        apk.Write(eocd);
        apk.SetLength(apk.Position);
    }

    private static byte[] SigningBlock(uint id, byte[] value)
    {
        var pairLength = 4L + value.Length;
        var blockSize = 8 + pairLength + 8 + Magic.Length;
        using var block = new MemoryStream();
        block.Write(UInt64(blockSize));
        block.Write(UInt64(pairLength));
        block.Write(UInt32(id));
        block.Write(value);
        block.Write(UInt64(blockSize));
        block.Write(Magic);
        return block.ToArray();
    }

    internal static byte[] LengthPrefixed(byte[] value) => Concat(UInt32((uint)value.Length), value);

    internal static byte[] UInt32(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] UInt64(long value)
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(part => part).ToArray();
}
