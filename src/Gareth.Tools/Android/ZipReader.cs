using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;
using System.Text;

namespace Gareth.Tools.Android;

public sealed class ZipReader
{
    private const int CentralHeaderLength = 46;
    private const int LocalHeaderLength = 30;

    private readonly Stream _stream;

    public ZipReader(Stream stream)
    {
        _stream = stream;
        Layout = ZipLayout.Read(stream);
        Entries = ReadCentralDirectory();
    }

    public ZipLayout Layout { get; }

    public IReadOnlyList<ZipEntryRecord> Entries { get; }

    public ZipEntryRecord Entry(string name) =>
        Entries.SingleOrDefault(entry => entry.Name == name)
            ?? throw new InvalidDataException($"The archive has no entry {name}.");

    public long DataOffset(ZipEntryRecord entry)
    {
        var header = new byte[LocalHeaderLength];
        _stream.Seek(entry.LocalHeaderOffset, SeekOrigin.Begin);
        _stream.ReadExactly(header);
        if (BinaryPrimitives.ReadUInt32LittleEndian(header) != ZipLayout.LocalHeaderSignature)
        {
            throw new InvalidDataException($"The local header of {entry.Name} is missing.");
        }

        return entry.LocalHeaderOffset + LocalHeaderLength
            + BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(26))
            + BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(28));
    }

    public byte[] ReadRaw(ZipEntryRecord entry)
    {
        var data = new byte[entry.CompressedSize];
        _stream.Seek(DataOffset(entry), SeekOrigin.Begin);
        _stream.ReadExactly(data);
        return data;
    }

    public void CopyRaw(ZipEntryRecord entry, Stream destination)
    {
        _stream.Seek(DataOffset(entry), SeekOrigin.Begin);
        var remaining = (long)entry.CompressedSize;
        var buffer = new byte[1 << 20];
        while (remaining > 0)
        {
            var read = _stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
            if (read == 0)
            {
                throw new EndOfStreamException($"The data of {entry.Name} is cut short.");
            }

            destination.Write(buffer, 0, read);
            remaining -= read;
        }
    }

    public byte[] Read(ZipEntryRecord entry)
    {
        var raw = ReadRaw(entry);
        byte[] data;
        if (entry.Method == ZipEntryRecord.Stored)
        {
            data = raw;
        }
        else if (entry.Method == ZipEntryRecord.Deflated)
        {
            data = new byte[entry.UncompressedSize];
            using var inflater = new DeflateStream(new MemoryStream(raw), CompressionMode.Decompress);
            inflater.ReadExactly(data);
        }
        else
        {
            throw new InvalidDataException($"{entry.Name} uses compression method {entry.Method}, which is not supported.");
        }

        if (Crc32.HashToUInt32(data) != entry.Crc32)
        {
            throw new InvalidDataException($"{entry.Name} fails its CRC check.");
        }

        return data;
    }

    private List<ZipEntryRecord> ReadCentralDirectory()
    {
        var directory = new byte[Layout.CentralDirectorySize];
        _stream.Seek(Layout.CentralDirectoryOffset, SeekOrigin.Begin);
        _stream.ReadExactly(directory);

        var entries = new List<ZipEntryRecord>();
        var position = 0;
        while (position < directory.Length)
        {
            var header = directory.AsSpan(position);
            if (BinaryPrimitives.ReadUInt32LittleEndian(header) != ZipLayout.CentralDirectorySignature)
            {
                throw new InvalidDataException($"The central directory is damaged at byte {position}.");
            }

            var nameLength = BinaryPrimitives.ReadUInt16LittleEndian(header[28..]);
            var extraLength = BinaryPrimitives.ReadUInt16LittleEndian(header[30..]);
            var commentLength = BinaryPrimitives.ReadUInt16LittleEndian(header[32..]);
            var nameBytes = header.Slice(CentralHeaderLength, nameLength).ToArray();

            entries.Add(new ZipEntryRecord(
                Encoding.UTF8.GetString(nameBytes),
                BinaryPrimitives.ReadUInt16LittleEndian(header[4..]),
                BinaryPrimitives.ReadUInt16LittleEndian(header[6..]),
                BinaryPrimitives.ReadUInt16LittleEndian(header[8..]),
                BinaryPrimitives.ReadUInt16LittleEndian(header[10..]),
                BinaryPrimitives.ReadUInt16LittleEndian(header[12..]),
                BinaryPrimitives.ReadUInt16LittleEndian(header[14..]),
                BinaryPrimitives.ReadUInt32LittleEndian(header[16..]),
                BinaryPrimitives.ReadUInt32LittleEndian(header[20..]),
                BinaryPrimitives.ReadUInt32LittleEndian(header[24..]),
                BinaryPrimitives.ReadUInt16LittleEndian(header[36..]),
                BinaryPrimitives.ReadUInt32LittleEndian(header[38..]),
                BinaryPrimitives.ReadUInt32LittleEndian(header[42..]),
                nameBytes,
                header.Slice(CentralHeaderLength + nameLength, extraLength).ToArray(),
                header.Slice(CentralHeaderLength + nameLength + extraLength, commentLength).ToArray()));

            position += CentralHeaderLength + nameLength + extraLength + commentLength;
        }

        return entries;
    }
}
