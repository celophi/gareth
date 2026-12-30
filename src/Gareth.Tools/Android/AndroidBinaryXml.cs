using System.Buffers.Binary;
using System.Text;

namespace Gareth.Tools.Android;

public sealed class AndroidBinaryXml
{
    public const byte TypeString = 0x03;
    public const byte TypeBoolean = 0x12;

    private const ushort XmlType = 0x0003;
    private const ushort StringPoolType = 0x0001;
    private const ushort ResourceMapType = 0x0180;
    private const ushort StartNamespaceType = 0x0100;
    private const ushort EndNamespaceType = 0x0101;
    private const ushort StartElementType = 0x0102;
    private const ushort EndElementType = 0x0103;
    private const ushort CdataType = 0x0104;
    private const uint Utf8Flag = 0x100;
    private const uint NoIndex = uint.MaxValue;
    private const int ChunkHeaderLength = 8;
    private const int StringPoolHeaderLength = 28;
    private const int NodeCommentOffset = 12;
    private const int AttributeLength = 20;
    private const uint True = uint.MaxValue;

    private readonly List<string> _strings;
    private readonly uint _stringPoolFlags;
    private readonly List<uint> _resourceIds;
    private readonly List<byte[]> _nodes;

    private AndroidBinaryXml(List<string> strings, uint stringPoolFlags, List<uint> resourceIds, List<byte[]> nodes)
    {
        _strings = strings;
        _stringPoolFlags = stringPoolFlags;
        _resourceIds = resourceIds;
        _nodes = nodes;
    }

    public static AndroidBinaryXml Parse(byte[] data)
    {
        if (data.Length < ChunkHeaderLength || BinaryPrimitives.ReadUInt16LittleEndian(data) != XmlType
            || BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4)) != data.Length)
        {
            throw new InvalidDataException("The manifest is not an Android binary XML document.");
        }

        List<string>? strings = null;
        uint flags = 0;
        var resourceIds = new List<uint>();
        var nodes = new List<byte[]>();

        for (var offset = (int)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(2)); offset < data.Length;)
        {
            var type = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
            var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 4));
            if (size < ChunkHeaderLength || offset + size > data.Length)
            {
                throw new InvalidDataException($"The manifest has a damaged chunk at byte {offset}.");
            }

            var chunk = data.AsSpan(offset, size);
            switch (type)
            {
                case StringPoolType:
                    (strings, flags) = ReadStringPool(chunk);
                    break;
                case ResourceMapType:
                    for (var position = BinaryPrimitives.ReadUInt16LittleEndian(chunk[2..]); position < size; position += 4)
                    {
                        resourceIds.Add(BinaryPrimitives.ReadUInt32LittleEndian(chunk[position..]));
                    }

                    break;
                case >= StartNamespaceType and <= CdataType:
                    nodes.Add(chunk.ToArray());
                    break;
                default:
                    throw new InvalidDataException($"The manifest has a chunk of type 0x{type:x4}, which is not supported.");
            }

            offset += size;
        }

        return new AndroidBinaryXml(
            strings ?? throw new InvalidDataException("The manifest has no string pool."), flags, resourceIds, nodes);
    }

    public IReadOnlyList<BinaryXmlElement> Elements()
    {
        var elements = new List<BinaryXmlElement>();
        var open = new List<string>();
        foreach (var node in _nodes.Where(node => Type(node) is StartElementType or EndElementType))
        {
            var name = String(UInt32(node, Extension(node) + 4));
            if (Type(node) == StartElementType)
            {
                open.Add(name);
                elements.Add(new BinaryXmlElement(
                    string.Join('/', open),
                    Enumerable.Range(0, AttributeCount(node)).Select(index => ReadAttribute(node, AttributeOffset(node, index))).ToList()));
            }
            else if (open.Count > 0 && open[^1] == name)
            {
                open.RemoveAt(open.Count - 1);
            }
            else
            {
                throw new InvalidDataException($"The manifest closes <{name}>, which is not the element that is open.");
            }
        }

        return open.Count == 0 ? elements : throw new InvalidDataException($"The manifest never closes <{open[^1]}>.");
    }

    public void SetBooleanAttribute(string elementName, string namespaceUri, string attributeName, uint resourceId, bool value)
    {
        var matches = _nodes.Where(node => Type(node) == StartElementType
                && UInt32(node, Extension(node)) == NoIndex
                && String(UInt32(node, Extension(node) + 4)) == elementName)
            .ToList();
        if (matches.Count != 1)
        {
            throw new InvalidDataException($"The manifest has {matches.Count} <{elementName}> elements, expected 1.");
        }

        var element = matches[0];
        var existing = Enumerable.Range(0, AttributeCount(element))
            .Select(index => AttributeOffset(element, index))
            .FirstOrDefault(offset => ResourceIdOf(UInt32(element, offset + 4)) == resourceId, -1);
        if (existing >= 0)
        {
            WriteBooleanValue(element, existing, value);
            return;
        }

        var nameIndex = Enumerable.Range(0, _resourceIds.Count).FirstOrDefault(index => _resourceIds[index] == resourceId && _strings[index] == attributeName, -1);
        if (nameIndex < 0)
        {
            nameIndex = InsertResourceString(attributeName, resourceId);
        }

        var namespaceIndex = _strings.IndexOf(namespaceUri);
        if (namespaceIndex < 0)
        {
            throw new InvalidDataException($"The manifest does not declare the namespace {namespaceUri}.");
        }

        var count = AttributeCount(element);
        var position = Enumerable.Range(0, count).FirstOrDefault(index =>
        {
            var id = ResourceIdOf(UInt32(element, AttributeOffset(element, index) + 4));
            return id == 0 || id > resourceId;
        }, count);

        var attribute = new byte[AttributeLength];
        BinaryPrimitives.WriteUInt32LittleEndian(attribute, (uint)namespaceIndex);
        BinaryPrimitives.WriteUInt32LittleEndian(attribute.AsSpan(4), (uint)nameIndex);
        BinaryPrimitives.WriteUInt32LittleEndian(attribute.AsSpan(8), NoIndex);
        BinaryPrimitives.WriteUInt16LittleEndian(attribute.AsSpan(12), 8);
        attribute[15] = TypeBoolean;
        BinaryPrimitives.WriteUInt32LittleEndian(attribute.AsSpan(16), value ? True : 0);

        var insertAt = AttributeOffset(element, 0) + (position * AttributeSize(element));
        var updated = new byte[element.Length + AttributeLength];
        element.AsSpan(0, insertAt).CopyTo(updated);
        attribute.CopyTo(updated, insertAt);
        element.AsSpan(insertAt).CopyTo(updated.AsSpan(insertAt + AttributeLength));

        BinaryPrimitives.WriteUInt32LittleEndian(updated.AsSpan(4), (uint)updated.Length);
        var extension = Extension(updated);
        BinaryPrimitives.WriteUInt16LittleEndian(updated.AsSpan(extension + 12), (ushort)(count + 1));
        foreach (var indexField in new[] { 14, 16, 18 })
        {
            var oneBased = BinaryPrimitives.ReadUInt16LittleEndian(updated.AsSpan(extension + indexField));
            if (oneBased != 0 && oneBased - 1 >= position)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(updated.AsSpan(extension + indexField), (ushort)(oneBased + 1));
            }
        }

        _nodes[_nodes.IndexOf(element)] = updated;
    }

    public byte[] ToBytes()
    {
        var stringPool = WriteStringPool();
        var resourceMap = new byte[ChunkHeaderLength + (_resourceIds.Count * 4)];
        BinaryPrimitives.WriteUInt16LittleEndian(resourceMap, ResourceMapType);
        BinaryPrimitives.WriteUInt16LittleEndian(resourceMap.AsSpan(2), ChunkHeaderLength);
        BinaryPrimitives.WriteUInt32LittleEndian(resourceMap.AsSpan(4), (uint)resourceMap.Length);
        for (var index = 0; index < _resourceIds.Count; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(resourceMap.AsSpan(ChunkHeaderLength + (index * 4)), _resourceIds[index]);
        }

        var length = ChunkHeaderLength + stringPool.Length + (_resourceIds.Count > 0 ? resourceMap.Length : 0) + _nodes.Sum(node => node.Length);
        using var output = new MemoryStream(length);
        var header = new byte[ChunkHeaderLength];
        BinaryPrimitives.WriteUInt16LittleEndian(header, XmlType);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(2), ChunkHeaderLength);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), (uint)length);
        output.Write(header);
        output.Write(stringPool);
        if (_resourceIds.Count > 0)
        {
            output.Write(resourceMap);
        }

        foreach (var node in _nodes)
        {
            output.Write(node);
        }

        return output.ToArray();
    }

    public void AddPackageQuery(string packageName)
    {
        const string androidNamespace = "http://schemas.android.com/apk/res/android";
        const uint nameResourceId = 0x01010003;
        var nameIndex = _resourceIds.FindIndex(id => id == nameResourceId);
        if (nameIndex < 0)
        {
            nameIndex = InsertResourceString("name", nameResourceId);
        }

        var start = _nodes.FindIndex(node => IsElement(node, StartElementType, "queries"));
        var end = _nodes.FindIndex(node => IsElement(node, EndElementType, start < 0 ? "manifest" : "queries"));
        if (end < 0)
        {
            throw new InvalidDataException("The manifest has no closing element for package queries.");
        }

        if (start >= 0 && _nodes.Skip(start + 1).Take(end - start - 1).Any(node =>
                IsElement(node, StartElementType, "package")
                && Enumerable.Range(0, AttributeCount(node)).Select(index => ReadAttribute(node, AttributeOffset(node, index)))
                    .Any(attribute => attribute.ResourceId == nameResourceId && attribute.Value == packageName)))
        {
            return;
        }

        var package = StartElement("package", 1);
        var offset = AttributeOffset(package, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(package.AsSpan(offset), StringIndex(androidNamespace));
        BinaryPrimitives.WriteUInt32LittleEndian(package.AsSpan(offset + 4), (uint)nameIndex);
        BinaryPrimitives.WriteUInt32LittleEndian(package.AsSpan(offset + 8), StringIndex(packageName));
        BinaryPrimitives.WriteUInt16LittleEndian(package.AsSpan(offset + 12), 8);
        package[offset + 15] = TypeString;
        BinaryPrimitives.WriteUInt32LittleEndian(package.AsSpan(offset + 16), StringIndex(packageName));

        List<byte[]> added = [package, EndElement("package")];
        if (start < 0)
        {
            added.Insert(0, StartElement("queries", 0));
            added.Add(EndElement("queries"));
        }

        _nodes.InsertRange(end, added);
    }

    private bool IsElement(byte[] node, ushort type, string name) =>
        Type(node) == type && UInt32(node, Extension(node)) == NoIndex && String(UInt32(node, Extension(node) + 4)) == name;

    private uint StringIndex(string value)
    {
        var index = _strings.IndexOf(value);
        if (index >= 0)
        {
            return (uint)index;
        }

        _strings.Add(value);
        return (uint)(_strings.Count - 1);
    }

    private byte[] StartElement(string name, ushort attributeCount)
    {
        var node = ElementNode(StartElementType, name, 36 + (attributeCount * AttributeLength));
        BinaryPrimitives.WriteUInt16LittleEndian(node.AsSpan(24), 20);
        BinaryPrimitives.WriteUInt16LittleEndian(node.AsSpan(26), AttributeLength);
        BinaryPrimitives.WriteUInt16LittleEndian(node.AsSpan(28), attributeCount);
        return node;
    }

    private byte[] EndElement(string name) => ElementNode(EndElementType, name, 24);

    private byte[] ElementNode(ushort type, string name, int length)
    {
        var node = new byte[length];
        BinaryPrimitives.WriteUInt16LittleEndian(node, type);
        BinaryPrimitives.WriteUInt16LittleEndian(node.AsSpan(2), 16);
        BinaryPrimitives.WriteUInt32LittleEndian(node.AsSpan(4), (uint)length);
        BinaryPrimitives.WriteUInt32LittleEndian(node.AsSpan(NodeCommentOffset), NoIndex);
        BinaryPrimitives.WriteUInt32LittleEndian(node.AsSpan(16), NoIndex);
        BinaryPrimitives.WriteUInt32LittleEndian(node.AsSpan(20), StringIndex(name));
        return node;
    }

    private static (List<string> Strings, uint Flags) ReadStringPool(ReadOnlySpan<byte> chunk)
    {
        var headerLength = BinaryPrimitives.ReadUInt16LittleEndian(chunk[2..]);
        var count = (int)BinaryPrimitives.ReadUInt32LittleEndian(chunk[8..]);
        var styleCount = BinaryPrimitives.ReadUInt32LittleEndian(chunk[12..]);
        var flags = BinaryPrimitives.ReadUInt32LittleEndian(chunk[16..]);
        var stringsStart = (int)BinaryPrimitives.ReadUInt32LittleEndian(chunk[20..]);
        if ((flags & Utf8Flag) != 0 || styleCount != 0)
        {
            throw new InvalidDataException("The manifest's string pool is UTF-8 or styled, which is not supported.");
        }

        var strings = new List<string>(count);
        for (var index = 0; index < count; index++)
        {
            var position = stringsStart + (int)BinaryPrimitives.ReadUInt32LittleEndian(chunk[(headerLength + (index * 4))..]);
            int length = BinaryPrimitives.ReadUInt16LittleEndian(chunk[position..]);
            position += 2;
            if ((length & 0x8000) != 0)
            {
                length = ((length & 0x7fff) << 16) | BinaryPrimitives.ReadUInt16LittleEndian(chunk[position..]);
                position += 2;
            }

            strings.Add(Encoding.Unicode.GetString(chunk.Slice(position, length * 2)));
        }

        return (strings, flags);
    }

    private byte[] WriteStringPool()
    {
        using var data = new MemoryStream();
        var offsets = new List<uint>();
        foreach (var value in _strings)
        {
            offsets.Add((uint)data.Length);
            var length = new byte[value.Length > 0x7fff ? 4 : 2];
            if (value.Length > 0x7fff)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)(0x8000 | (value.Length >> 16)));
                BinaryPrimitives.WriteUInt16LittleEndian(length.AsSpan(2), (ushort)(value.Length & 0xffff));
            }
            else
            {
                BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)value.Length);
            }

            data.Write(length);
            data.Write(Encoding.Unicode.GetBytes(value));
            data.Write([0, 0]);
        }

        while (data.Length % 4 != 0)
        {
            data.WriteByte(0);
        }

        var stringsStart = StringPoolHeaderLength + (offsets.Count * 4);
        var pool = new byte[stringsStart + data.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(pool, StringPoolType);
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AsSpan(2), StringPoolHeaderLength);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.AsSpan(4), (uint)pool.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.AsSpan(8), (uint)offsets.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.AsSpan(16), _stringPoolFlags);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.AsSpan(20), (uint)stringsStart);
        for (var index = 0; index < offsets.Count; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(pool.AsSpan(StringPoolHeaderLength + (index * 4)), offsets[index]);
        }

        data.ToArray().CopyTo(pool, stringsStart);
        return pool;
    }

    private int InsertResourceString(string value, uint resourceId)
    {
        var position = _resourceIds.Count;
        _strings.Insert(position, value);
        _resourceIds.Insert(position, resourceId);

        foreach (var node in _nodes)
        {
            Shift(node, NodeCommentOffset, position);
            var extension = Extension(node);
            switch (Type(node))
            {
                case StartNamespaceType or EndNamespaceType or EndElementType:
                    Shift(node, extension, position);
                    Shift(node, extension + 4, position);
                    break;
                case StartElementType:
                    Shift(node, extension, position);
                    Shift(node, extension + 4, position);
                    for (var index = 0; index < AttributeCount(node); index++)
                    {
                        var offset = AttributeOffset(node, index);
                        Shift(node, offset, position);
                        Shift(node, offset + 4, position);
                        Shift(node, offset + 8, position);
                        if (node[offset + 15] == TypeString)
                        {
                            Shift(node, offset + 16, position);
                        }
                    }

                    break;
                case CdataType:
                    Shift(node, extension, position);
                    if (node[extension + 7] == TypeString)
                    {
                        Shift(node, extension + 8, position);
                    }

                    break;
            }
        }

        return position;
    }

    private static void Shift(byte[] node, int offset, int insertedAt)
    {
        var index = UInt32(node, offset);
        if (index != NoIndex && index >= insertedAt)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(node.AsSpan(offset), index + 1);
        }
    }

    private static void WriteBooleanValue(byte[] element, int offset, bool value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(element.AsSpan(offset + 8), NoIndex);
        element[15 + offset] = TypeBoolean;
        BinaryPrimitives.WriteUInt32LittleEndian(element.AsSpan(offset + 16), value ? True : 0);
    }

    private BinaryXmlAttributeEntry ReadAttribute(byte[] element, int offset)
    {
        var namespaceIndex = UInt32(element, offset);
        var nameIndex = UInt32(element, offset + 4);
        var dataType = element[offset + 15];
        var data = UInt32(element, offset + 16);
        return new BinaryXmlAttributeEntry(
            namespaceIndex == NoIndex ? string.Empty : String(namespaceIndex),
            String(nameIndex),
            ResourceIdOf(nameIndex),
            dataType,
            dataType == TypeString ? String(data) : $"0x{data:x8}");
    }

    private uint ResourceIdOf(uint stringIndex) => stringIndex < _resourceIds.Count ? _resourceIds[(int)stringIndex] : 0;

    private string String(uint index) =>
        index < _strings.Count ? _strings[(int)index] : throw new InvalidDataException($"The manifest refers to string {index}, which does not exist.");

    private static ushort Type(byte[] node) => BinaryPrimitives.ReadUInt16LittleEndian(node);

    private static int Extension(byte[] node) => BinaryPrimitives.ReadUInt16LittleEndian(node.AsSpan(2));

    private static int AttributeCount(byte[] element) => BinaryPrimitives.ReadUInt16LittleEndian(element.AsSpan(Extension(element) + 12));

    private static int AttributeSize(byte[] element) => BinaryPrimitives.ReadUInt16LittleEndian(element.AsSpan(Extension(element) + 10));

    private static int AttributeOffset(byte[] element, int index) =>
        Extension(element) + BinaryPrimitives.ReadUInt16LittleEndian(element.AsSpan(Extension(element) + 8)) + (index * AttributeSize(element));

    private static uint UInt32(byte[] node, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(node.AsSpan(offset));
}
