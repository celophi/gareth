using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Quests;
using Gareth.Application.Rankings;

namespace Gareth.Api.Rankings;

public static class RankingEndpoints
{
    public static IEndpointRouteBuilder MapRankingEndpoints(this IEndpointRouteBuilder app)
    {
        var ranking = app.MapGroup("/api").WithTags("Ranking");

        ranking.MapPost("/quest/event/ranking/list", ListAsync).WithName("QuestEventRankingList");
        ranking.MapPost("/quest/event/report", ReportAsync).WithName("QuestEventReport");
        ranking.MapPost("/party/ranking/gets", GetPartiesAsync).WithName("PartyRankingGets");
        ranking.MapPost("/party/ranking/sets", SetPartiesAsync).WithName("PartyRankingSets");
        ranking.MapPost("/party/ranking/recommend", RecommendPartyAsync).WithName("PartyRankingRecommend");

        return app;
    }

    private static async Task<GameResult> ListAsync(
        GameRequest<RankingListRequestViewModel> request, HttpRequest httpRequest, IRankingService rankingService)
    {
        var page = await rankingService.ListAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MasterEventId ?? 0,
            request.Payload.RankOffset ?? 0,
            request.Payload.SelfOnly ?? false);

        return new GameResult(new RankingListResponseViewModel(
            0, [.. page.Entries.Select(RankingScoreStructViewModel.From)], EventReportStructViewModel.From(page.Record)));
    }

    private static async Task<GameResult> ReportAsync(
        GameRequest<EventReportRequestViewModel> request, HttpRequest httpRequest, IRankingService rankingService)
    {
        var record = await rankingService.ReportAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MasterEventId ?? 0,
            request.Payload.TargetUserId ?? 0);

        return new GameResult(new EventReportResponseViewModel(0, EventReportStructViewModel.From(record)));
    }

    private static async Task<GameResult> GetPartiesAsync(
        GameRequest<RankingPartyGetsRequestViewModel> request, HttpRequest httpRequest, IRankingService rankingService)
    {
        var parties = await rankingService.GetPartiesAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MasterQuestEpisodeId ?? 0);

        return new GameResult(new RankingPartiesResponseViewModel(0, [.. parties.Select(RankingPartyStructViewModel.From)]));
    }

    private static async Task<GameResult> SetPartiesAsync(
        GameRequest<RankingPartySetsRequestViewModel> request, HttpRequest httpRequest, IRankingService rankingService)
    {
        var parties = await rankingService.SetPartiesAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            [.. (request.Payload.RankingParties ?? []).OfType<RankingPartyRequestViewModel>().Select(party => party.ToRankingParty())]);

        return new GameResult(new RankingPartiesResponseViewModel(0, [.. parties.Select(RankingPartyStructViewModel.From)]));
    }

    private static async Task<GameResult> RecommendPartyAsync(
        GameRequest<RankingPartyRecommendRequestViewModel> request, HttpRequest httpRequest, IRankingService rankingService)
    {
        var party = await rankingService.RecommendPartyAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MasterQuestEpisodeId ?? 0,
            request.Payload.PartyId ?? 0,
            request.Payload.AttributeType ?? 0);

        return new GameResult(new RankingPartyRecommendResponseViewModel(0, RankingPartyStructViewModel.From(party)));
    }
}
