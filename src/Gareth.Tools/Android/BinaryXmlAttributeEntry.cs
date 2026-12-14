namespace Gareth.Tools.Android;

public sealed record BinaryXmlAttributeEntry(string NamespaceUri, string Name, uint ResourceId, byte DataType, string Value)
{
    public override string ToString() => $"{NamespaceUri}:{Name}(0x{ResourceId:x8})=[{DataType:x2}]{Value}";
}
