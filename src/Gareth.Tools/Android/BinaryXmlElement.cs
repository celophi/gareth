namespace Gareth.Tools.Android;

public sealed record BinaryXmlElement(string Path, IReadOnlyList<BinaryXmlAttributeEntry> Attributes)
{
    public string Name => Path[(Path.LastIndexOf('/') + 1)..];
}
