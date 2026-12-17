namespace Gareth.Api.Protocol;

public sealed record GameProtocolOptions
{
    public const string Section = "Game";

    public string ServerHash { get; init; } = "gareth";

    public string? CatalogHash { get; init; }
}
