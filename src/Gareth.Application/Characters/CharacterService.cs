using Gareth.Application.Players;
using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Characters;

internal class CharacterService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    TimeProvider timeProvider) : ICharacterService
{
    public async Task<CharacterGrowth> LimitBreakAsync(string? userId, string characterId, IReadOnlyCollection<string> materialIds)
    {
        var player = await playerService.GetAsync(userId);
        var growth = player.LimitBreakCharacter(characterId, materialIds, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return growth;
    }

    public async Task<CharacterGrowth> EvolveAsync(string? userId, string characterId, IReadOnlyCollection<string> materialIds)
    {
        var player = await playerService.GetAsync(userId);
        var growth = player.EvolveCharacter(characterId, materialIds, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return growth;
    }

    public async Task<CharacterGrowth> AwakeAsync(string? userId, string characterId)
    {
        var player = await playerService.GetAsync(userId);
        var growth = player.AwakeCharacter(characterId, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return growth;
    }

    public async Task<CharacterSale> SellAsync(string? userId, IReadOnlyCollection<string> characterIds)
    {
        var player = await playerService.GetAsync(userId);
        var sale = player.SellCharacters(characterIds, masterDataProvider, randomProvider, timeProvider.GetUtcNow());

        if (sale.Sold.Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return sale;
    }

    public async Task<CharacterRefine> RefineAsync(string? userId, string characterId, IReadOnlyList<Balance> tomes)
    {
        var player = await playerService.GetAsync(userId);
        var refine = player.RefineCharacter(characterId, tomes, masterDataProvider, timeProvider.GetUtcNow());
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
