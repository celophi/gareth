using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Api.Users;
using Gareth.Application.Players;
using Gareth.Domain.Players;

namespace Gareth.Api.Parties;

public static class PartyEndpoints
{
    public static IEndpointRouteBuilder MapPartyEndpoints(this IEndpointRouteBuilder app)
    {
        var party = app.MapGroup("/api/party").WithTags("Party");

        party.MapPost("/gets", GetPartiesAsync).WithName("PartyGets");
        party.MapPost("/sets", SetPartiesAsync).WithName("PartySets");
        party.MapPost("/multi/gets", GetMultiPartiesAsync).WithName("PartyMultiGets");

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

    private static Task<GameResult> GetMultiPartiesAsync() =>
        Task.FromResult(new GameResult(new PartyMultiGetsResponseViewModel(0, [])));
}
