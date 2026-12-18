using System.ComponentModel.DataAnnotations;

namespace Gareth.Api.Ggl;

public sealed record GglOptions
{
    public const string Section = "Ggl";

    [Required(ErrorMessage = "Set Ggl:AppId, or leave it out to use the game's own.")]
    public string AppId { get; init; } = "701804407732287";

    public string PlaceholderKeyword { get; init; } = "⁣eom-local-placeholder⁣";
}
