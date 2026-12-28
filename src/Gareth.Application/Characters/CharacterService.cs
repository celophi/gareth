using Gareth.Application.Players;
using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Application.Characters;

internal class CharacterService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    TimeProvider timeProvider) : ICharacterService
{
    public Task<CharacterGrowth> LimitBreakAsync(UserId userId, string characterId, IReadOnlyCollection<string> materialIds) =>
        playerChanges.ApplyAsync(userId, player => player.LimitBreakCharacter(characterId, materialIds, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<CharacterGrowth> EvolveAsync(UserId userId, string characterId, IReadOnlyCollection<string> materialIds) =>
        playerChanges.ApplyAsync(userId, player => player.EvolveCharacter(characterId, materialIds, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<LinkLevelReceipt> ReceiveLinkLevelsAsync(UserId userId, long? masterIdentityId) =>
        playerChanges.ApplyAsync(userId, player => player.ReceiveLinkLevels(masterIdentityId, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<IReadOnlyList<LinkLevel>> ConfirmLinkLevelsAsync(UserId userId, IReadOnlyList<long> masterIdentityIds) =>
        playerChanges.ApplyAsync(userId, player => player.ConfirmLinkLevels(masterIdentityIds));

    public Task<CharacterGrowth> AwakeAsync(UserId userId, string characterId) =>
        playerChanges.ApplyAsync(userId, player => player.AwakeCharacter(characterId, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<CharacterSale> SellAsync(UserId userId, IReadOnlyCollection<string> characterIds) =>
        playerChanges.ApplyAsync(userId, player => player.SellCharacters(characterIds, masterDataProvider, randomProvider, timeProvider.GetUtcNow()), sale => sale.Sold.Count > 0);

    public Task<CharacterRefine> RefineAsync(UserId userId, string characterId, IReadOnlyList<Balance> tomes) =>
        playerChanges.ApplyAsync(userId, player => player.RefineCharacter(characterId, tomes, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<CharacterRefine> RefineStatusAsync(UserId userId, string characterId, IReadOnlyList<Balance> serums) =>
        playerChanges.ApplyAsync(userId, player => player.RefineCharacterStatus(characterId, serums, masterDataProvider));

    public Task<CharacterSet> SetAsync(UserId userId, IReadOnlyList<CharacterChange> changes) =>
        playerChanges.ApplyAsync(userId, player => player.SetCharacters(changes, masterDataProvider));
}
