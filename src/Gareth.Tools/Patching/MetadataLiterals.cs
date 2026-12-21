using System.Buffers.Binary;
using System.Text;

namespace Gareth.Tools.Patching;

public static class MetadataLiterals
{
    private const uint Magic = 0xFAB11BAF;
    private const int SupportedVersion = 27;
    private const int StringLiteralDataOffsetField = 16;

    public static (int Offset, int Length) StringLiteralData(byte[] metadata)
    {
        if (metadata.Length < StringLiteralDataOffsetField + 8
            || BinaryPrimitives.ReadUInt32LittleEndian(metadata) != Magic
            || BinaryPrimitives.ReadInt32LittleEndian(metadata.AsSpan(4)) != SupportedVersion)
        {
            throw new OperatorException($"global-metadata.dat is not IL2CPP metadata version {SupportedVersion}.");
        }

        var offset = BinaryPrimitives.ReadInt32LittleEndian(metadata.AsSpan(StringLiteralDataOffsetField));
        var length = BinaryPrimitives.ReadInt32LittleEndian(metadata.AsSpan(StringLiteralDataOffsetField + 4));
        if (offset < 0 || length < 0 || offset + (long)length > metadata.Length)
        {
            throw new OperatorException("global-metadata.dat has a string literal table outside the file.");
        }

        return (offset, length);
    }

    public static int Find(byte[] metadata, LiteralPatch literal)
    {
        var (offset, length) = StringLiteralData(metadata);
        var blob = metadata.AsSpan(offset, length);
        var stock = Encoding.UTF8.GetBytes(literal.Stock);

        var first = blob.IndexOf(stock);
        if (first < 0)
        {
            throw new OperatorException($"{literal.Name}: the client does not contain '{literal.Stock}'. Is this the supported APK?");
        }

        if (blob[(first + 1)..].IndexOf(stock) >= 0)
        {
            throw new OperatorException($"{literal.Name}: the client contains '{literal.Stock}' more than once.");
        }

        return offset + first;
    }

    public static void Apply(byte[] metadata, IEnumerable<LiteralPatch> literals)
    {
        foreach (var literal in literals)
        {
            var patched = Encoding.UTF8.GetBytes(literal.Patched);
            if (patched.Length != Encoding.UTF8.GetByteCount(literal.Stock))
            {
                throw new OperatorException($"{literal.Name}: the replacement must be as long as the original.");
            }

            patched.CopyTo(metadata, Find(metadata, literal));
        }
    }
}
