namespace Gareth.Tools.Unity;

public static class SerializedFile
{
    private const int SupportedVersion = 22;
    private const int VersionOffset = 8;
    private const int EndiannessOffset = 16;
    private const int LargeHeaderOffset = 20;
    private const int MonoBehaviourClass = 114;
    private const int HashLength = 16;
    private const int TypeTreeNodeLength = 32;

    public static IReadOnlyList<UnityObject> ReadObjects(byte[] file)
        => ReadObjectLocations(file).Select(location => location.Object).ToList();

    public static byte[] ReplaceTextAssets(byte[] file, IReadOnlyDictionary<string, Func<byte[], byte[]>> replacements)
    {
        var modified = (byte[])file.Clone();
        var remaining = replacements.Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var location in ReadObjectLocations(file).Where(location => location.Object.ClassId == UnityObject.TextAssetClass))
        {
            var reader = new UnityReader(location.Object.Data, bigEndian: false);
            var name = reader.AlignedText();
            if (!replacements.TryGetValue(name, out var replace))
            {
                continue;
            }

            if (!remaining.Remove(name))
            {
                throw new InvalidDataException($"The Unity file contains more than one {name} text asset.");
            }

            var length = reader.Int32();
            var offset = reader.Position;
            var original = reader.Bytes(length).ToArray();
            var updated = replace(original);
            if (updated.Length != length)
            {
                throw new InvalidDataException($"The {name} text asset changed length.");
            }

            updated.CopyTo(modified, location.Offset + offset);
        }

        if (remaining.Count != 0)
        {
            throw new InvalidDataException($"The Unity file has no text asset {remaining.Order(StringComparer.Ordinal).First()}.");
        }

        return modified;
    }

    private static IReadOnlyList<ObjectLocation> ReadObjectLocations(byte[] file)
    {
        var header = new UnityReader(file, bigEndian: true);
        header.MoveTo(VersionOffset);
        var version = header.Int32();
        if (version != SupportedVersion)
        {
            throw new InvalidDataException($"The Unity file has format version {version}; only {SupportedVersion} is supported.");
        }

        header.MoveTo(EndiannessOffset);
        var bigEndian = header.Byte() != 0;
        header.MoveTo(LargeHeaderOffset);
        _ = header.Int32();
        _ = header.Int64();
        var dataOffset = header.Int64();
        _ = header.Int64();

        var metadata = new UnityReader(file, bigEndian);
        metadata.MoveTo(header.Position);
        return ReadObjectTable(metadata, new UnityReader(file, bigEndian), dataOffset, ReadClassIds(metadata));
    }

    private static List<int> ReadClassIds(UnityReader metadata)
    {
        _ = metadata.NullTerminatedText();
        _ = metadata.Int32();
        var hasTypeTree = metadata.Byte() != 0;

        var classIds = new List<int>();
        var count = metadata.Int32();
        for (var index = 0; index < count; index++)
        {
            var classId = metadata.Int32();
            classIds.Add(classId);
            metadata.Skip(sizeof(byte) + sizeof(short));
            metadata.Skip(classId == MonoBehaviourClass ? HashLength * 2 : HashLength);
            if (hasTypeTree)
            {
                var nodes = metadata.Int32();
                var textLength = metadata.Int32();
                metadata.Skip(((long)nodes * TypeTreeNodeLength) + textLength);
                metadata.Skip((long)metadata.Int32() * sizeof(int));
            }
        }

        return classIds;
    }

    private static List<ObjectLocation> ReadObjectTable(UnityReader metadata, UnityReader contents, long dataOffset, List<int> classIds)
    {
        var objects = new List<ObjectLocation>();
        var count = metadata.Int32();
        for (var index = 0; index < count; index++)
        {
            metadata.Align(4);
            var pathId = metadata.Int64();
            contents.MoveTo(dataOffset + metadata.Int64());
            var offset = contents.Position;
            var data = contents.Bytes(metadata.Int32()).ToArray();
            var type = metadata.Int32();
            if (type < 0 || type >= classIds.Count)
            {
                throw new InvalidDataException($"Object {pathId} has type {type}, which the Unity file does not define.");
            }

            objects.Add(new ObjectLocation(new UnityObject(pathId, classIds[type], data), offset));
        }

        return objects;
    }

    private sealed record ObjectLocation(UnityObject Object, int Offset);
}
