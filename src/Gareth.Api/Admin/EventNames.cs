using System.Globalization;
using System.Text.RegularExpressions;

namespace Gareth.Api.Admin;

public static partial class EventNames
{
    private static readonly (string Kind, string Name)[] Kinds =
    [
        ("event_scenario", "Story event"),
        ("event_ranking", "Ranked event"),
        ("event_treasure_rush", "Treasure rush"),
        ("event_challenge", "Challenge"),
        ("event_boss_rush", "Boss rush"),
        ("event_stagnation", "Co-op quests"),
        ("event_present", "Gift quest"),
        ("campaign", "Campaign gift quest"),
    ];

    public static string Of(string releaseLabel)
    {
        var label = releaseLabel.StartsWith("release.", StringComparison.Ordinal) ? releaseLabel["release.".Length..] : releaseLabel;
        var (kind, name) = Kinds.FirstOrDefault(entry => label.StartsWith(entry.Kind + "_", StringComparison.Ordinal));
        if (kind is null)
        {
            return label;
        }

        var rest = label[(kind.Length + 1)..];
        var month = MonthPattern().Match(rest);
        if (!month.Success && int.TryParse(rest, CultureInfo.InvariantCulture, out var number))
        {
            return $"{name} {number}";
        }

        var part = PartPattern().Match(rest);
        var when = month.Success
            ? $", {new DateOnly(int.Parse(month.Groups["year"].Value, CultureInfo.InvariantCulture), int.Parse(month.Groups["month"].Value, CultureInfo.InvariantCulture), 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture)}"
            : string.Empty;
        var suffix = rest.Contains("_multi", StringComparison.Ordinal) ? " (co-op)" : part.Success && rest.Contains("_present_", StringComparison.Ordinal) ? $" (part {part.Groups["part"].Value})" : string.Empty;

        return name + when + suffix;
    }

    [GeneratedRegex(@"^(?<year>20\d\d)(?<month>0[1-9]|1[0-2])")]
    private static partial Regex MonthPattern();

    [GeneratedRegex(@"_(?<part>\d+)$")]
    private static partial Regex PartPattern();
}
