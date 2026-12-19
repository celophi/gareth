using Gareth.Api.Characters;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Equipments;
using Gareth.Domain.Inventories;

namespace Gareth.Api.Equipments;

public static class EquipmentEndpoints
{
    public static IEndpointRouteBuilder MapEquipmentEndpoints(this IEndpointRouteBuilder app)
    {
        var equipment = app.MapGroup("/api/equipment").WithTags("Equipment");

        equipment.MapPost("/sets", SetLockAsync).WithName("EquipmentSets");
        equipment.MapPost("/equip", SetWearersAsync).WithName("EquipmentEquip");
        equipment.MapPost("/refine", UpgradeAsync).WithName("EquipmentRefine");
        equipment.MapPost("/sell", SellAsync).WithName("EquipmentSell");
        equipment.MapPost("/reset", ResetAsync).WithName("EquipmentReset");

        return equipment;
    }

    private static async Task<GameResult> SetLockAsync(
        GameRequest<EquipmentSetsRequestViewModel> request,
        HttpRequest httpRequest,
        IEquipmentService equipmentService)
    {
        var equipment = await equipmentService.SetLockAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.EquipmentId ?? string.Empty,
            request.Payload.IsLocked ?? false);

        return new GameResult(new EquipmentSetsResponseViewModel(0, EquipmentStructViewModel.From(equipment)));
    }

    private static async Task<GameResult> SetWearersAsync(
        GameRequest<EquipmentEquipRequestViewModel> request,
        HttpRequest httpRequest,
        IEquipmentService equipmentService)
    {
        var change = await equipmentService.SetWearersAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            (request.Payload.Equipments ?? [])
                .DistinctBy(equipment => equipment.EquipmentId)
                .ToDictionary(equipment => equipment.EquipmentId ?? string.Empty, equipment => equipment.CharacterId ?? string.Empty));

        return new GameResult(CharacterEquipResponseViewModel.From(change));
    }

    private static async Task<GameResult> UpgradeAsync(
        GameRequest<EquipmentRefineRequestViewModel> request,
        HttpRequest httpRequest,
        IEquipmentService equipmentService)
    {
        var upgrade = await equipmentService.UpgradeAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.EquipmentId ?? string.Empty,
            [.. (request.Payload.Items ?? []).Select(item => new Balance(item.MasterItemId, item.Quantity))]);

        return new GameResult(EquipmentRefineResponseViewModel.From(upgrade));
    }

    private static async Task<GameResult> SellAsync(
        GameRequest<EquipmentSellRequestViewModel> request,
        HttpRequest httpRequest,
        IEquipmentService equipmentService)
    {
        var sale = await equipmentService.SellAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.EquipmentIds ?? []);

        return new GameResult(new EquipmentSellResponseViewModel(
            0, RewardStructViewModel.Empty.WithBalances(sale.Items, [sale.Lucre])));
    }

    private static async Task<GameResult> ResetAsync(
        GameRequest<EquipmentResetRequestViewModel> request,
        HttpRequest httpRequest,
        IEquipmentService equipmentService)
    {
        var reset = await equipmentService.ResetAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.EquipmentId ?? string.Empty);

        return new GameResult(EquipmentResetResponseViewModel.From(reset));
    }
}
