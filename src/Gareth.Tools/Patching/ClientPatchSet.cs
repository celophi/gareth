namespace Gareth.Tools.Patching;

public sealed record ClientPatchSet(
    IReadOnlyList<BytePatch> Code,
    IReadOnlyList<BytePatch> Dex,
    IReadOnlyList<LiteralTemplate> Literals,
    ManifestAttributePatch Cleartext,
    IReadOnlyList<PackageQueryPatch> PackageQueries)
{
    public IReadOnlyList<LiteralPatch> LiteralsFor(PatchSettings settings) =>
        Literals.Select(literal => literal.For(settings)).ToList();

    public ManifestAttributePatch? CleartextFor(PatchSettings settings) =>
        settings.Server.IsHttps ? null : Cleartext;
}
