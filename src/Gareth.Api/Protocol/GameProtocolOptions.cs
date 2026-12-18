using System.ComponentModel.DataAnnotations;

namespace Gareth.Api.Protocol;

public sealed record GameProtocolOptions
{
    public const string Section = "Game";

    [Required(ErrorMessage = "Set Game:ServerHash, or leave it out to use gareth.")]
    public string ServerHash { get; init; } = "gareth";

    [RegularExpression("[0-9a-f]{32}", ErrorMessage = "Set Game:CatalogHash to the 32-character hash that prepare prints, or leave it empty.")]
    public string? CatalogHash { get; init; }
}
