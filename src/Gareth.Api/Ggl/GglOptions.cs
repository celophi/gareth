using System.ComponentModel.DataAnnotations;

namespace Gareth.Api.Ggl;

public sealed record GglOptions
{
    public const string Section = "Ggl";

    [Required(ErrorMessage = "Set Ggl:AppId to the app id the game expects, 701804407732287.")]
    public string AppId { get; init; } = string.Empty;

    [Required(ErrorMessage = "Set Ggl:PlaceholderKeyword to a word no player name contains. With none, the game refuses every name.")]
    public string PlaceholderKeyword { get; init; } = string.Empty;

    public string BlockedWords { get; init; } = string.Empty;

    public IReadOnlyList<string> BlockedWordList =>
        [.. BlockedWords
            .Split([',', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => word.ToLowerInvariant())
            .Distinct()];
}
