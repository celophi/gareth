namespace Gareth.Tools.Android;

public sealed record ZipEntryRecord(
    string Name,
    ushort VersionMadeBy,
    ushort VersionNeeded,
    ushort Flags,
    ushort Method,
    ushort LastModifiedTime,
    ushort LastModifiedDate,
    uint Crc32,
    uint CompressedSize,
    uint UncompressedSize,
    ushort InternalAttributes,
    uint ExternalAttributes,
    long LocalHeaderOffset,
    byte[] NameBytes,
    byte[] CentralExtra,
    byte[] Comment)
{
    public const ushort Stored = 0;
    public const ushort Deflated = 8;
}
