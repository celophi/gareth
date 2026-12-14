namespace Gareth.Tools.Patching;

public sealed record ManifestAttributePatch(string Name, string Element, string Attribute, uint ResourceId, bool Value, string Description);
