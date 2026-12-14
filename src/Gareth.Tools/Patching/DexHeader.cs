using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace Gareth.Tools.Patching;

public static class DexHeader
{
    private const int ChecksumOffset = 8;
    private const int SignatureOffset = 12;
    private const int SignatureEnd = 32;

    [SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "The DEX file format defines its header signature as SHA-1. It is a checksum here, not security.")]
    public static void Fix(byte[] dex)
    {
        SHA1.HashData(dex.AsSpan(SignatureEnd)).CopyTo(dex, SignatureOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(dex.AsSpan(ChecksumOffset), Adler32.Compute(dex.AsSpan(SignatureOffset)));
    }

    public static bool IsValid(byte[] dex)
    {
        var copy = (byte[])dex.Clone();
        Fix(copy);
        return copy.AsSpan(ChecksumOffset, SignatureEnd - ChecksumOffset).SequenceEqual(dex.AsSpan(ChecksumOffset, SignatureEnd - ChecksumOffset));
    }
}
