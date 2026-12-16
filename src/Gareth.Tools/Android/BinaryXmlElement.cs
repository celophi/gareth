namespace Gareth.Tools.Android;

public sealed record BinaryXmlElement(string Name, IReadOnlyList<BinaryXmlAttributeEntry> Attributes);
