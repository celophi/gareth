using System.Globalization;
using Gareth.Application.Moderation;

namespace Gareth.Api.Ggl;

public sealed record KeywordListEntryViewModel(string Timestamp, IReadOnlyList<KeywordViewModel> Keywords)
{
    public const int TypeSubstring = 0;
    public const int RankBlack = 0;
    public const int RankGray = 1;

    public static KeywordListEntryViewModel From(KeywordList list) => new(
        list.ListedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
        [
            new KeywordViewModel(1, TypeSubstring, RankGray, list.Placeholder),
            .. list.BlockedWords.Select((word, index) => new KeywordViewModel(index + 2, TypeSubstring, RankBlack, word)),
        ]);
}
