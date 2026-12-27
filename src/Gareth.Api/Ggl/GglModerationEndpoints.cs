using Gareth.Api.Protocol;
using Gareth.Application.Moderation;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Ggl;

public static class GglModerationEndpoints
{
    public static IEndpointRouteBuilder MapGglModerationEndpoints(this IEndpointRouteBuilder app)
    {
        var moderate = app.MapGglGroup("/moderate").WithTags("GGL");

        moderate.MapMethods("/keywordlist", [HttpMethods.Get, HttpMethods.Post], GetKeywordList).WithName("GglKeywordList");
        moderate.MapMethods("/restriction", [HttpMethods.Get, HttpMethods.Post], GetRestriction).WithName("GglRestriction");
        moderate.MapMethods("/filtering/commit", [HttpMethods.Get, HttpMethods.Post], CommitFiltering).WithName("GglFilteringCommit");

        return app;
    }

    private static IResult GetKeywordList(IKeywordService keywordService, IOptions<GglOptions> options)
    {
        var keywords = keywordService.List(options.Value.PlaceholderKeyword, options.Value.BlockedWordList);

        return TypedResults.Json(
            new GglEntryResponseViewModel<KeywordListEntryViewModel>(KeywordListEntryViewModel.From(keywords)), GglJson.Options);
    }

    private static IResult GetRestriction() =>
        TypedResults.Json(new GglEntryResponseViewModel<RestrictionEntryViewModel>(new RestrictionEntryViewModel([])), GglJson.Options);

    private static IResult CommitFiltering() =>
        TypedResults.Json(new GglEntryResponseViewModel<EmptyEntryViewModel>(new EmptyEntryViewModel()), GglJson.Options);
}
