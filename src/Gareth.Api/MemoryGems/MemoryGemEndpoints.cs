using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.MemoryGems;
using Gareth.Domain.Inventories;

namespace Gareth.Api.MemoryGems;

public static class MemoryGemEndpoints
{
    public static IEndpointRouteBuilder MapMemoryGemEndpoints(this IEndpointRouteBuilder app)
    {
        var memoryGem = app.MapGroup("/api/memorygem").WithTags("MemoryGem");

        memoryGem.MapPost("/sets", SetLockAsync).WithName("MemoryGemSets");
        memoryGem.MapPost("/equip", EquipAsync).WithName("MemoryGemEquip");
        memoryGem.MapPost("/refine", RefineAsync).WithName("MemoryGemRefine");
        memoryGem.MapPost("/limitbreak", LimitBreakAsync).WithName("MemoryGemLimitBreak");
        memoryGem.MapPost("/sell", SellAsync).WithName("MemoryGemSell");

        return memoryGem;
    }

    private static async Task<GameResult> SetLockAsync(
        GameRequest<MemoryGemSetsRequestViewModel> request,
        HttpRequest httpRequest,
        IMemoryGemService memoryGemService)
    {
        var memoryGem = await memoryGemService.SetLockAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MemoryGemId ?? string.Empty,
            request.Payload.IsLocked ?? false);

        return new GameResult(new MemoryGemSetsResponseViewModel(0, MemoryGemStructViewModel.From(memoryGem)));
    }

    private static async Task<GameResult> EquipAsync(
        GameRequest<MemoryGemEquipRequestViewModel> request,
        HttpRequest httpRequest,
        IMemoryGemService memoryGemService)
    {
        var change = await memoryGemService.EquipAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            [.. (request.Payload.Characters ?? [])
                .Select(character => (character.CharacterId ?? string.Empty, character.MemoryGemId ?? string.Empty))],
            [.. (request.Payload.MemoryGems ?? [])
                .Select(memoryGem => (memoryGem.MemoryGemId ?? string.Empty, memoryGem.CharacterId ?? string.Empty))]);

        return new GameResult(MemoryGemEquipResponseViewModel.From(change));
    }

    private static async Task<GameResult> RefineAsync(
        GameRequest<MemoryGemRefineRequestViewModel> request,
        HttpRequest httpRequest,
        IMemoryGemService memoryGemService)
    {
        var refine = await memoryGemService.RefineAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MemoryGemId ?? string.Empty,
            [.. (request.Payload.Items ?? []).Select(item => new Balance(item.MasterItemId, item.Quantity))]);

        return new GameResult(MemoryGemRefineResponseViewModel.From(refine));
    }

    private static async Task<GameResult> LimitBreakAsync(
        GameRequest<MemoryGemLimitBreakRequestViewModel> request,
        HttpRequest httpRequest,
        IMemoryGemService memoryGemService)
    {
        var limitBreak = await memoryGemService.LimitBreakAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MemoryGemId ?? string.Empty,
            request.Payload.MemoryGemIds ?? []);

        return new GameResult(MemoryGemLimitBreakResponseViewModel.From(limitBreak));
    }

    private static async Task<GameResult> SellAsync(
        GameRequest<MemoryGemSellRequestViewModel> request,
        HttpRequest httpRequest,
        IMemoryGemService memoryGemService)
    {
        var sale = await memoryGemService.SellAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MemoryGemIds ?? []);

        return new GameResult(new MemoryGemSellResponseViewModel(
            0, RewardStructViewModel.Empty.WithBalances([], [sale.LucreTotal])));
    }
}
