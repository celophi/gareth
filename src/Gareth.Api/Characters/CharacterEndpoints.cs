using Gareth.Api.Protocol;
using Gareth.Application.Equipments;
using Gareth.Application.ManaBoards;

namespace Gareth.Api.Characters;

public static class CharacterEndpoints
{
    public static IEndpointRouteBuilder MapCharacterEndpoints(this IEndpointRouteBuilder app)
    {
        var character = app.MapGroup("/api/character").WithTags("Character");

        character.MapPost("/equip", EquipAsync).WithName("CharacterEquip");
        character.MapPost("/manaboard/refine", UnlockManaBoardPanelsAsync).WithName("CharacterManaBoardRefine");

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
}
