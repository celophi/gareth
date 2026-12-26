using System.Globalization;
using Gareth.Api.Protocol;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Ggl;

public static class GglModerationEndpoints
{
    public const int KeywordTypeSubstring = 0;
    public const int KeywordRankBlack = 0;
    public const int KeywordRankGray = 1;

    public static IEndpointRouteBuilder MapGglModerationEndpoints(this IEndpointRouteBuilder app)
    {
        var moderate = app.MapGglGroup("/moderate").WithTags("GGL");

        moderate.MapMethods("/keywordlist", [HttpMethods.Get, HttpMethods.Post], GetKeywordList).WithName("GglKeywordList");
        moderate.MapMethods("/restriction", [HttpMethods.Get, HttpMethods.Post], GetRestriction).WithName("GglRestriction");
        moderate.MapMethods("/filtering/commit", [HttpMethods.Get, HttpMethods.Post], CommitFiltering).WithName("GglFilteringCommit");

        return app;
    }

    private static IResult GetKeywordList(TimeProvider timeProvider, IOptions<GglOptions> options) =>
        TypedResults.Json(
            new GglEntryResponseViewModel<KeywordListEntryViewModel>(new KeywordListEntryViewModel(
                timeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                [
                    new KeywordViewModel(1, KeywordTypeSubstring, KeywordRankGray, options.Value.PlaceholderKeyword),
                    .. options.Value.BlockedWordList.Select((word, index) =>
                        new KeywordViewModel(index + 2, KeywordTypeSubstring, KeywordRankBlack, word)),
                ])),
            GglJson.Options);

    private static IResult GetRestriction() =>
        TypedResults.Json(new GglEntryResponseViewModel<RestrictionEntryViewModel>(new RestrictionEntryViewModel([])), GglJson.Options);

    private static IResult CommitFiltering() =>
        TypedResults.Json(new GglEntryResponseViewModel<EmptyEntryViewModel>(new EmptyEntryViewModel()), GglJson.Options);
}
