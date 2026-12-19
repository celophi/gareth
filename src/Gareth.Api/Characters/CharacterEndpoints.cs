using Gareth.Api.Protocol;
using Gareth.Application.Characters;
using Gareth.Application.Equipments;
using Gareth.Application.ManaBoards;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Api.Characters;

public static class CharacterEndpoints
{
    public static IEndpointRouteBuilder MapCharacterEndpoints(this IEndpointRouteBuilder app)
    {
        var character = app.MapGroup("/api/character").WithTags("Character");

        character.MapPost("/equip", EquipAsync).WithName("CharacterEquip");
        character.MapPost("/manaboard/refine", UnlockManaBoardPanelsAsync).WithName("CharacterManaBoardRefine");
        character.MapPost("/refine", RefineAsync).WithName("CharacterRefine");
        character.MapPost("/sets", SetAsync).WithName("CharacterSets");
        character.MapPost("/status/refine", RefineStatusAsync).WithName("CharacterStatusRefine");

        return character;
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
