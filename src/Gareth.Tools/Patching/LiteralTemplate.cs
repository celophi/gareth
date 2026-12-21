namespace Gareth.Tools.Patching;

public sealed record LiteralTemplate(string Name, string Stock, LiteralTarget Target, string Description, string? Region = null)
{
    public LiteralPatch For(PatchSettings settings)
    {
        var replacement = Target switch
        {
            LiteralTarget.Api => RegionTagged(settings.Server.BaseUrl),
            LiteralTarget.Maintenance => $"{settings.Server.BaseUrl}/maintenance",
            LiteralTarget.Assets => $"{settings.Server.BaseUrl}/assets/",
            LiteralTarget.ResponseKey => settings.ResponsePublicKey,
            _ => settings.Server.BaseUrl,
        };

        if (Target == LiteralTarget.ResponseKey && replacement.Length != Stock.Length)
        {
            throw new OperatorException(
                $"The response-signing public key must be RSA-1024, {Stock.Length} characters in base64 like the client's own. Make one with keygen.");
        }

        if (replacement.Length > Stock.Length)
        {
            throw new OperatorException($"'{replacement}' is longer than the address it replaces, '{Stock}'.");
        }

        return new LiteralPatch(Name, Stock, replacement.PadRight(Stock.Length, '/'), Description);
    }

    private string RegionTagged(string baseUrl) =>
        Region is not null && baseUrl.Length + Region.Length + 1 <= Stock.Length ? $"{baseUrl}/{Region}" : baseUrl;
}
