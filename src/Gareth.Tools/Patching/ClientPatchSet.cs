namespace Gareth.Tools.Patching;

public sealed record ClientPatchSet(
    IReadOnlyList<BytePatch> Code,
    IReadOnlyList<BytePatch> Dex,
    IReadOnlyList<LiteralTemplate> Literals,
    ManifestAttributePatch Manifest)
{
    public IReadOnlyList<LiteralPatch> LiteralsFor(PatchSettings settings) =>
        Literals.Select(literal => literal.For(settings)).ToList();
}
