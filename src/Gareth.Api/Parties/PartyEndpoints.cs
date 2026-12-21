using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Api.Users;
using Gareth.Application.Parties;
using Gareth.Application.Players;
using Gareth.Domain.Parties;

namespace Gareth.Api.Parties;

public static class PartyEndpoints
{
    public static IEndpointRouteBuilder MapPartyEndpoints(this IEndpointRouteBuilder app)
    {
        var party = app.MapGroup("/api/party").WithTags("Party");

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
        IPlayerService playerService)
    {
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new PartyGetsResponseViewModel(
            0,
            [.. player.PartiesOrStarter().Select(PartyStructViewModel.From)]));
    }

    private static async Task<GameResult> SetPartiesAsync(
        GameRequest<PartySetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var parties = (request.Payload.Parties ?? [])
            .Select(party => new Party(
                party.PartyId,
                (party.Slots ?? []).Select(slot => new PartySlot(
                    slot.MainCharacterId ?? string.Empty,
                    slot.SubCharacterId ?? string.Empty,
                    slot.MainScore ?? 0,
                    slot.SubScore ?? 0)).ToList(),
                party.MasterItemIds ?? [],
                party.MasterUserTitleId ?? 0,
                party.MasterUserTitleIdForEfficacy ?? 0,
                party.Score ?? 0))
            .ToList();

        var (status, stored) = await playerService.SetPartiesAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            parties,
            request.Payload.PartyId);

        return new GameResult(new PartySetsResponseViewModel(
            0,
            UserStatusViewModel.From(status),
            [.. stored.Select(PartyStructViewModel.From)]));
    }

    private static async Task<GameResult> RecommendAsync(
        GameRequest<PartyRecommendRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var recommended = await partyService.RecommendPartyAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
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
        IPlayerService playerService)
    {
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new PartyMultiGetsResponseViewModel(
            0,
            [.. player.MultiPartiesOrStarter().Select(MultiPartyStructViewModel.From)]));
    }

    private static async Task<GameResult> SetMultiPartiesAsync(
        GameRequest<PartyMultiSetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var parties = (request.Payload.MultiParties ?? [])
            .OfType<MultiPartyRequestViewModel>()
            .Select(party => new MultiParty(
                party.PartyId,
                [.. (party.Slots ?? []).Select(slot => new MultiPartySlot(slot?.CharacterId ?? string.Empty, slot?.Score ?? 0))],
                party.MasterItemIds ?? [],
                party.MasterUserTitleId ?? 0,
                party.MasterUserTitleIdForEfficacy ?? 0,
                party.Score ?? 0))
            .ToList();

        var (status, stored) = await partyService.SetMultiPartiesAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            parties,
            request.Payload.PartyId);

        return new GameResult(new PartyMultiSetsResponseViewModel(
            0,
            UserStatusViewModel.From(status),
            [.. stored.Select(MultiPartyStructViewModel.From)]));
    }

    private static async Task<GameResult> RecommendMultiAsync(
        GameRequest<PartyRecommendRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var party = await partyService.RecommendMultiPartyAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.PartyId ?? PartyBook.StarterPartyId,
            request.Payload.AttributeType ?? 0);

        return new GameResult(new PartyMultiRecommendResponseViewModel(0, MultiPartyStructViewModel.From(party)));
    }

    private static async Task<GameResult> GetSupportPartyAsync(
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new PartySupportGetsResponseViewModel(0, SupportPartyStructViewModel.From(player.SupportSlotsOrStarter())));
    }

    private static async Task<GameResult> SetSupportPartyAsync(
        GameRequest<PartySupportSetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPartyService partyService)
    {
        var slots = (request.Payload.SupportParty?.Slots ?? [])
            .OfType<SupportPartySlotRequestViewModel>()
            .Select(slot => new SupportPartySlot(slot.Attribute ?? 0, slot.CharacterId ?? string.Empty, slot.Score ?? 0))
            .ToList();

        var stored = await partyService.SetSupportSlotsAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), slots);

        return new GameResult(new PartySupportSetsResponseViewModel(0, SupportPartyStructViewModel.From(stored)));
    }
}
