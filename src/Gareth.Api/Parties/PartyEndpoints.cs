using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Parties;
using Gareth.Application.Players;
using Gareth.Domain.Parties;
using Gareth.Domain.Providers;

namespace Gareth.Api.Parties;

public static class PartyEndpoints
{
    public static IEndpointRouteBuilder MapPartyEndpoints(this IEndpointRouteBuilder app)
    {
        var party = app.MapGameGroup("/party").WithTags("Party");

        party.MapPost("/gets", GetPartiesAsync).WithName("PartyGets");
        party.MapPost("/sets", SetPartiesAsync).WithName("PartySets");
        party.MapPost("/recommend", RecommendAsync).WithName("PartyRecommend");
        party.MapPost("/multi/gets", GetMultiPartiesAsync).WithName("PartyMultiGets");
        party.MapPost("/multi/sets", SetMultiPartiesAsync).WithName("PartyMultiSets");
        party.MapPost("/multi/recommend", RecommendMultiAsync).WithName("PartyMultiRecommend");
        party.MapPost("/support/gets", GetSupportPartyAsync).WithName("PartySupportGets");
        party.MapPost("/support/sets", SetSupportPartyAsync).WithName("PartySupportSets");

        return party;
    }

    private static async Task<GameResult> GetPartiesAsync(
        HttpRequest httpRequest,
        IPlayerService playerService,
        IMasterDataProvider masterDataProvider)
    {
        var player = await playerService.GetAsync(httpRequest.PlayerId());

        return new GameResult(new PartyGetsResponseViewModel(
            0,
            [.. player.PartiesWithPower(masterDataProvider).Select(PartyStructViewModel.From)]));
    }

    private static async Task<GameResult> SetPartiesAsync(
        GameRequest<PartySetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var parties = (request.Payload.Parties ?? []).OfType<PartyRequestViewModel>().Select(party => party.ToParty()).ToList();

        var (status, stored) = await partyService.SetPartiesAsync(
            httpRequest.PlayerId(),
            parties,
            request.Payload.PartyId);

        return new GameResult(new PartySetsResponseViewModel(
            0,
            UserStatusStructViewModel.From(status),
            [.. stored.Select(PartyStructViewModel.From)]));
    }

    private static async Task<GameResult> RecommendAsync(
        GameRequest<PartyRecommendRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var recommended = await partyService.RecommendPartyAsync(
            httpRequest.PlayerId(),
            request.Payload.PartyId ?? PartyBook.StarterPartyId,
            request.Payload.AttributeType ?? 0);

        return new GameResult(new PartyRecommendResponseViewModel(
            0,
            PartyStructViewModel.From(recommended.Party),
            [.. recommended.Characters.Select(CharacterStructViewModel.From)],
            []));
    }

    private static async Task<GameResult> GetMultiPartiesAsync(
        HttpRequest httpRequest,
        IPlayerService playerService,
        IMasterDataProvider masterDataProvider)
    {
        var player = await playerService.GetAsync(httpRequest.PlayerId());

        return new GameResult(new PartyMultiGetsResponseViewModel(
            0,
            [.. player.MultiPartiesWithPower(masterDataProvider).Select(MultiPartyStructViewModel.From)]));
    }

    private static async Task<GameResult> SetMultiPartiesAsync(
        GameRequest<PartyMultiSetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var parties = (request.Payload.MultiParties ?? []).OfType<MultiPartyRequestViewModel>().Select(party => party.ToMultiParty()).ToList();

        var (status, stored) = await partyService.SetMultiPartiesAsync(
            httpRequest.PlayerId(),
            parties,
            request.Payload.PartyId);

        return new GameResult(new PartyMultiSetsResponseViewModel(
            0,
            UserStatusStructViewModel.From(status),
            [.. stored.Select(MultiPartyStructViewModel.From)]));
    }

    private static async Task<GameResult> RecommendMultiAsync(
        GameRequest<PartyRecommendRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var party = await partyService.RecommendMultiPartyAsync(
            httpRequest.PlayerId(),
            request.Payload.PartyId ?? PartyBook.StarterPartyId,
            request.Payload.AttributeType ?? 0);

        return new GameResult(new PartyMultiRecommendResponseViewModel(0, MultiPartyStructViewModel.From(party)));
    }

    private static async Task<GameResult> GetSupportPartyAsync(
        HttpRequest httpRequest,
        IPlayerService playerService,
        IMasterDataProvider masterDataProvider)
    {
        var player = await playerService.GetAsync(httpRequest.PlayerId());

        return new GameResult(new PartySupportGetsResponseViewModel(0, SupportPartyStructViewModel.From(player.SupportSlotsWithPower(masterDataProvider))));
    }

    private static async Task<GameResult> SetSupportPartyAsync(
        GameRequest<PartySupportSetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var slots = (request.Payload.SupportParty?.Slots ?? []).OfType<SupportPartySlotRequestViewModel>().Select(slot => slot.ToSupportPartySlot()).ToList();

        var stored = await partyService.SetSupportSlotsAsync(httpRequest.PlayerId(), slots);

        return new GameResult(new PartySupportSetsResponseViewModel(0, SupportPartyStructViewModel.From(stored)));
    }
}
