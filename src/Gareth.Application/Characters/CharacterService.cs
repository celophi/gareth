using Gareth.Application.Players;
using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Characters;

internal class CharacterService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    TimeProvider timeProvider) : ICharacterService
{
    public Task<CharacterGrowth> LimitBreakAsync(string? userId, string characterId, IReadOnlyCollection<string> materialIds) =>
        playerChanges.ApplyAsync(userId, player => player.LimitBreakCharacter(characterId, materialIds, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<CharacterGrowth> EvolveAsync(string? userId, string characterId, IReadOnlyCollection<string> materialIds) =>
        playerChanges.ApplyAsync(userId, player => player.EvolveCharacter(characterId, materialIds, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<CharacterGrowth> AwakeAsync(string? userId, string characterId) =>
        playerChanges.ApplyAsync(userId, player => player.AwakeCharacter(characterId, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<CharacterSale> SellAsync(string? userId, IReadOnlyCollection<string> characterIds) =>
        playerChanges.ApplyAsync(userId, player => player.SellCharacters(characterIds, masterDataProvider, randomProvider, timeProvider.GetUtcNow()), sale => sale.Sold.Count > 0);

    public Task<CharacterRefine> RefineAsync(string? userId, string characterId, IReadOnlyList<Balance> tomes) =>
        playerChanges.ApplyAsync(userId, player => player.RefineCharacter(characterId, tomes, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<CharacterRefine> RefineStatusAsync(string? userId, string characterId, IReadOnlyList<Balance> serums) =>
        playerChanges.ApplyAsync(userId, player => player.RefineCharacterStatus(characterId, serums, masterDataProvider));

    public Task<CharacterSet> SetAsync(string? userId, IReadOnlyList<CharacterChange> changes) =>
        playerChanges.ApplyAsync(userId, player => player.SetCharacters(changes, masterDataProvider));
}
