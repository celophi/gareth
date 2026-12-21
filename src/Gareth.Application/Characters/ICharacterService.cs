using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Application.Characters;

public interface ICharacterService
{
    Task<CharacterRefine> RefineAsync(UserId userId, string characterId, IReadOnlyList<Balance> tomes);

    Task<CharacterRefine> RefineStatusAsync(UserId userId, string characterId, IReadOnlyList<Balance> serums);

    Task<CharacterGrowth> LimitBreakAsync(UserId userId, string characterId, IReadOnlyCollection<string> materialIds);

    Task<CharacterGrowth> EvolveAsync(UserId userId, string characterId, IReadOnlyCollection<string> materialIds);

    Task<CharacterGrowth> AwakeAsync(UserId userId, string characterId);

    Task<CharacterSale> SellAsync(UserId userId, IReadOnlyCollection<string> characterIds);

    Task<CharacterSet> SetAsync(UserId userId, IReadOnlyList<CharacterChange> changes);

    Task<LinkLevelReceipt> ReceiveLinkLevelsAsync(UserId userId, long? masterIdentityId);

    Task<IReadOnlyList<LinkLevel>> ConfirmLinkLevelsAsync(UserId userId, IReadOnlyList<long> masterIdentityIds);
}
