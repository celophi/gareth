using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Characters;
using Gareth.Application.Equipments;
using Gareth.Application.ManaBoards;
using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;

namespace Gareth.Api.Characters;

public static class CharacterEndpoints
{
    public static IEndpointRouteBuilder MapCharacterEndpoints(this IEndpointRouteBuilder app)
    {
        var character = app.MapGroup("/api/character").WithTags("Character");

        character.MapPost("/awake", AwakeAsync).WithName("CharacterAwake");
        character.MapPost("/equip", EquipAsync).WithName("CharacterEquip");
        character.MapPost("/evolve", EvolveAsync).WithName("CharacterEvolve");
        character.MapPost("/limitbreak", LimitBreakAsync).WithName("CharacterLimitBreak");
        character.MapPost("/manaboard/refine", UnlockManaBoardPanelsAsync).WithName("CharacterManaBoardRefine");
        character.MapPost("/refine", RefineAsync).WithName("CharacterRefine");
        character.MapPost("/sell", SellAsync).WithName("CharacterSell");
        character.MapPost("/sets", SetAsync).WithName("CharacterSets");
        character.MapPost("/status/refine", RefineStatusAsync).WithName("CharacterStatusRefine");

        return character;
    }

    private static async Task<GameResult> AwakeAsync(
        GameRequest<CharacterAwakeRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var growth = await characterService.AwakeAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.CharacterId ?? string.Empty);

        return new GameResult(CharacterAwakeResponseViewModel.From(growth));
    }

    private static async Task<GameResult> EvolveAsync(
        GameRequest<CharacterGrowthRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var growth = await characterService.EvolveAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.CharacterId ?? string.Empty,
            request.Payload.CharacterIds ?? []);

        return new GameResult(CharacterGrowthResponseViewModel.From(growth));
    }

    private static async Task<GameResult> LimitBreakAsync(
        GameRequest<CharacterGrowthRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var growth = await characterService.LimitBreakAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.CharacterId ?? string.Empty,
            request.Payload.CharacterIds ?? []);

        return new GameResult(CharacterGrowthResponseViewModel.From(growth));
    }

    private static async Task<GameResult> SellAsync(
        GameRequest<CharacterSellRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var sale = await characterService.SellAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.CharacterIds ?? []);

        return new GameResult(new CharacterSellResponseViewModel(0, RewardStructViewModel.Empty.WithRewards(sale.Granted)));
    }

    private static async Task<GameResult> EquipAsync(
        GameRequest<CharacterEquipRequestViewModel> request,
        HttpRequest httpRequest,
        IEquipmentService equipmentService)
    {
        var change = await equipmentService.EquipAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.CharacterId ?? string.Empty,
            request.Payload.EquipmentIds ?? []);

        return new GameResult(CharacterEquipResponseViewModel.From(change));
    }

    private static async Task<GameResult> RefineAsync(
        GameRequest<CharacterRefineRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var refine = await characterService.RefineAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.CharacterId ?? string.Empty,
            [.. (request.Payload.Items ?? []).Select(item => new Balance(item.MasterItemId, item.Quantity))]);

        return new GameResult(CharacterRefineResponseViewModel.From(refine));
    }

    private static async Task<GameResult> RefineStatusAsync(
        GameRequest<CharacterStatusRefineRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var refine = await characterService.RefineStatusAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.CharacterId ?? string.Empty,
            [.. (request.Payload.StatusItems ?? []).Select(item => new Balance(item.MasterItemId, item.Quantity))]);

        return new GameResult(CharacterStatusRefineResponseViewModel.From(refine));
    }

    private static async Task<GameResult> UnlockManaBoardPanelsAsync(
        GameRequest<CharacterManaBoardRefineRequestViewModel> request,
        HttpRequest httpRequest,
        IManaBoardService manaBoardService)
    {
        var unlock = await manaBoardService.UnlockAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.CharacterId ?? string.Empty,
            request.Payload.MasterManaBoardPanelIds ?? [],
            request.Payload.UseGem ?? false);

        return new GameResult(CharacterManaBoardRefineResponseViewModel.From(unlock));
    }

    private static async Task<GameResult> SetAsync(
        GameRequest<CharacterSetsRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var set = await characterService.SetAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            [.. (request.Payload.Characters ?? []).OfType<CharacterSetsCharacterViewModel>().Select(character => new CharacterChange(
                character.CharacterId ?? string.Empty,
                character.MasterWeaponId,
                character.MasterCharacterStrategyIds,
                character.IsLocked))]);

        return new GameResult(CharacterSetsResponseViewModel.From(set));
    }
}
