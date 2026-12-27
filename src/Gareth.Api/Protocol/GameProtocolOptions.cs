using System.ComponentModel.DataAnnotations;

namespace Gareth.Api.Protocol;

public sealed record GameProtocolOptions
{
    public const string Section = "Game";

    [Required(ErrorMessage = "Set Game:ServerHash, such as gareth.")]
    public string ServerHash { get; init; } = string.Empty;

    [RegularExpression("[0-9a-f]{32}", ErrorMessage = "Set Game:CatalogHash to the 32-character hash that prepare prints, or leave it empty.")]
    public string? CatalogHash { get; init; }

    public string? PreparedCatalogHash => string.IsNullOrEmpty(CatalogHash) ? null : CatalogHash;
}
