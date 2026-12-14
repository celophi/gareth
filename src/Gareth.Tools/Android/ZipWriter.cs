using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;

namespace Gareth.Tools.Android;

public sealed class ZipWriter(Stream output)
{
    public const int StoredAlignment = 4;
    private const ushort DataDescriptorFlag = 0x0008;
    private const ushort AlignmentExtraId = 0xd935;
    private const int AlignmentExtraHeaderLength = 6;
    private const int LocalHeaderLength = 30;

    private readonly List<ZipEntryRecord> _written = [];

    public void CopyEntry(ZipEntryRecord entry, Action<Stream> writeRawData) =>
        Write(entry with { Flags = (ushort)(entry.Flags & ~DataDescriptorFlag) }, writeRawData);

    public void AddEntry(ZipEntryRecord template, byte[] data)
    {
        byte[] raw;
        if (template.Method == ZipEntryRecord.Stored)
        {
            raw = data;
        }
        else
        {
            using var compressed = new MemoryStream();
            using (var deflater = new DeflateStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                deflater.Write(data);
            }

            raw = compressed.ToArray();
        }

        var entry = template with
        {
            Flags = (ushort)(template.Flags & ~DataDescriptorFlag),
            Crc32 = Crc32.HashToUInt32(data),
            CompressedSize = (uint)raw.Length,
            UncompressedSize = (uint)data.Length,
        };
        Write(entry, stream => stream.Write(raw));
    }

    public long FinishEntries() => output.Position;

    public byte[] CentralDirectory()
    {
        using var directory = new MemoryStream();
        Span<byte> header = stackalloc byte[46];
        foreach (var entry in _written)
        {
            header.Clear();
            BinaryPrimitives.WriteUInt32LittleEndian(header, ZipLayout.CentralDirectorySignature);
            BinaryPrimitives.WriteUInt16LittleEndian(header[4..], entry.VersionMadeBy);
            BinaryPrimitives.WriteUInt16LittleEndian(header[6..], entry.VersionNeeded);
            BinaryPrimitives.WriteUInt16LittleEndian(header[8..], entry.Flags);
            BinaryPrimitives.WriteUInt16LittleEndian(header[10..], entry.Method);
            BinaryPrimitives.WriteUInt16LittleEndian(header[12..], entry.LastModifiedTime);
            BinaryPrimitives.WriteUInt16LittleEndian(header[14..], entry.LastModifiedDate);
            BinaryPrimitives.WriteUInt32LittleEndian(header[16..], entry.Crc32);
            BinaryPrimitives.WriteUInt32LittleEndian(header[20..], entry.CompressedSize);
            BinaryPrimitives.WriteUInt32LittleEndian(header[24..], entry.UncompressedSize);
            BinaryPrimitives.WriteUInt16LittleEndian(header[28..], (ushort)entry.NameBytes.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(header[30..], (ushort)entry.CentralExtra.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(header[32..], (ushort)entry.Comment.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(header[36..], entry.InternalAttributes);
            BinaryPrimitives.WriteUInt32LittleEndian(header[38..], entry.ExternalAttributes);
            BinaryPrimitives.WriteUInt32LittleEndian(header[42..], checked((uint)entry.LocalHeaderOffset));
            directory.Write(header);
            directory.Write(entry.NameBytes);
            directory.Write(entry.CentralExtra);
            directory.Write(entry.Comment);
        }

        return directory.ToArray();
    }

    public byte[] EndOfCentralDirectory(long centralDirectoryOffset, int centralDirectorySize)
    {
        var record = new byte[ZipLayout.EndOfCentralDirectoryLength];
        BinaryPrimitives.WriteUInt32LittleEndian(record, ZipLayout.EndOfCentralDirectorySignature);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), checked((ushort)_written.Count));
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), checked((ushort)_written.Count));
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(12), (uint)centralDirectorySize);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(ZipLayout.CentralDirectoryOffsetField), checked((uint)centralDirectoryOffset));
        return record;
    }

    private void Write(ZipEntryRecord entry, Action<Stream> writeRawData)
    {
        var offset = output.Position;
        var extra = entry.Method == ZipEntryRecord.Stored
            ? AlignmentExtra(offset + LocalHeaderLength + entry.NameBytes.Length)
            : [];

        Span<byte> header = stackalloc byte[LocalHeaderLength];
        BinaryPrimitives.WriteUInt32LittleEndian(header, ZipLayout.LocalHeaderSignature);
        BinaryPrimitives.WriteUInt16LittleEndian(header[4..], entry.VersionNeeded);
        BinaryPrimitives.WriteUInt16LittleEndian(header[6..], entry.Flags);
        BinaryPrimitives.WriteUInt16LittleEndian(header[8..], entry.Method);
        BinaryPrimitives.WriteUInt16LittleEndian(header[10..], entry.LastModifiedTime);
        BinaryPrimitives.WriteUInt16LittleEndian(header[12..], entry.LastModifiedDate);
        BinaryPrimitives.WriteUInt32LittleEndian(header[14..], entry.Crc32);
        BinaryPrimitives.WriteUInt32LittleEndian(header[18..], entry.CompressedSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header[22..], entry.UncompressedSize);
        BinaryPrimitives.WriteUInt16LittleEndian(header[26..], (ushort)entry.NameBytes.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(header[28..], (ushort)extra.Length);
        output.Write(header);
        output.Write(entry.NameBytes);
        output.Write(extra);

        var dataStart = output.Position;
        writeRawData(output);
        if (output.Position - dataStart != entry.CompressedSize)
        {
            throw new InvalidDataException($"{entry.Name}: wrote {output.Position - dataStart} bytes, expected {entry.CompressedSize}.");
        }

        _written.Add(entry with { LocalHeaderOffset = offset });
    }

    private static byte[] AlignmentExtra(long extraStart)
    {
        var padding = (int)((StoredAlignment - ((extraStart + AlignmentExtraHeaderLength) % StoredAlignment)) % StoredAlignment);
        var extra = new byte[AlignmentExtraHeaderLength + padding];
        BinaryPrimitives.WriteUInt16LittleEndian(extra, AlignmentExtraId);
        BinaryPrimitives.WriteUInt16LittleEndian(extra.AsSpan(2), (ushort)(extra.Length - 4));
        BinaryPrimitives.WriteUInt16LittleEndian(extra.AsSpan(4), StoredAlignment);
        return extra;
    }
}
