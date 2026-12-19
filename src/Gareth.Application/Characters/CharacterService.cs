using Gareth.Application.Players;
using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Characters;

internal class CharacterService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider) : ICharacterService
{
    public async Task<CharacterRefine> RefineAsync(string? userId, string characterId, IReadOnlyList<Balance> tomes)
    {
        var player = await playerService.GetAsync(userId);
        var refine = player.RefineCharacter(characterId, tomes, masterDataProvider);
        await playerRepository.UpdateAsync(player);

        return refine;
    }

    public async Task<CharacterRefine> RefineStatusAsync(string? userId, string characterId, IReadOnlyList<Balance> serums)
    {
        var player = await playerService.GetAsync(userId);
        var refine = player.RefineCharacterStatus(characterId, serums, masterDataProvider);
        await playerRepository.UpdateAsync(player);

        return refine;
    }

    public async Task<CharacterSet> SetAsync(string? userId, IReadOnlyList<CharacterChange> changes)
    {
        var player = await playerService.GetAsync(userId);
        var set = player.SetCharacters(changes, masterDataProvider);
        await playerRepository.UpdateAsync(player);

        return set;
    }
}
