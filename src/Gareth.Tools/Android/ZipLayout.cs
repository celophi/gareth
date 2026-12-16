using System.Buffers.Binary;

namespace Gareth.Tools.Android;

public sealed record ZipLayout(long CentralDirectoryOffset, long CentralDirectorySize, long EndOfCentralDirectoryOffset)
{
    public const uint EndOfCentralDirectorySignature = 0x06054b50;
    public const uint CentralDirectorySignature = 0x02014b50;
    public const uint LocalHeaderSignature = 0x04034b50;
    public const int EndOfCentralDirectoryLength = 22;
    public const int CentralDirectoryOffsetField = 16;
    private const int MaximumCommentLength = ushort.MaxValue;

    public static ZipLayout Read(Stream stream)
    {
        var searchLength = (int)Math.Min(stream.Length, EndOfCentralDirectoryLength + MaximumCommentLength);
        var tail = new byte[searchLength];
        stream.Seek(-searchLength, SeekOrigin.End);
        stream.ReadExactly(tail);

        for (var position = searchLength - EndOfCentralDirectoryLength; position >= 0; position--)
        {
            var record = tail.AsSpan(position);
            if (BinaryPrimitives.ReadUInt32LittleEndian(record) != EndOfCentralDirectorySignature
                || position + EndOfCentralDirectoryLength + BinaryPrimitives.ReadUInt16LittleEndian(record[20..]) != searchLength)
            {
                continue;
            }

            var size = BinaryPrimitives.ReadUInt32LittleEndian(record[12..]);
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(record[CentralDirectoryOffsetField..]);
            if (size == uint.MaxValue || offset == uint.MaxValue || BinaryPrimitives.ReadUInt16LittleEndian(record[10..]) == ushort.MaxValue)
            {
                throw new InvalidDataException("ZIP64 archives are not supported.");
            }

            return new ZipLayout(offset, size, stream.Length - searchLength + position);
        }

        throw new InvalidDataException("The file is not a zip archive: it has no end of central directory record.");
    }
}
