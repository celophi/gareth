using System.Globalization;
using System.Text.RegularExpressions;

namespace Gareth.Api.Admin;

public static partial class HarvestNames
{
    private const string ReleaseCelebration = "release.lottery_202204_release_start";

    public static string Of(string releaseLabel, long masterLotteryPointItemId)
    {
        if (releaseLabel == ReleaseCelebration)
        {
            return "Release Celebration Harvest";
        }

        var match = LabelPattern().Match(releaseLabel);
        if (!match.Success)
        {
            return $"Harvest trader points {masterLotteryPointItemId}";
        }

        var culture = CultureInfo.InvariantCulture;
        var kind = culture.TextInfo.ToTitleCase(match.Groups["kind"].Value.Replace('_', ' '));
        var month = new DateOnly(int.Parse(match.Groups["year"].Value, culture), int.Parse(match.Groups["month"].Value, culture), 1);

        return $"{kind} Harvest ({month.ToString("MMMM yyyy", culture)})";
    }

    public static string OfShop(string? name, long masterLotteryShopId) =>
        name is null ? $"Harvest {masterLotteryShopId}" : MonthPrefixPattern().Replace(name, string.Empty);

    [GeneratedRegex(@"^[A-Z][a-z]{2} \d{4} ")]
    private static partial Regex MonthPrefixPattern();

    [GeneratedRegex(@"^release\.lottery_(?<year>20\d\d)(?<month>0[1-9]|1[0-2])_(?<kind>.+?)(_start)?$")]
    private static partial Regex LabelPattern();
}
