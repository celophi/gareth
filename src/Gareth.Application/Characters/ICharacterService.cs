using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Application.Characters;

public interface ICharacterService
{
    Task<CharacterRefine> RefineAsync(string? userId, string characterId, IReadOnlyList<Balance> tomes);

    Task<CharacterRefine> RefineStatusAsync(string? userId, string characterId, IReadOnlyList<Balance> serums);

    Task<CharacterGrowth> LimitBreakAsync(string? userId, string characterId, IReadOnlyCollection<string> materialIds);

    Task<CharacterGrowth> EvolveAsync(string? userId, string characterId, IReadOnlyCollection<string> materialIds);

    Task<CharacterGrowth> AwakeAsync(string? userId, string characterId);

    Task<CharacterSale> SellAsync(string? userId, IReadOnlyCollection<string> characterIds);

    Task<CharacterSet> SetAsync(string? userId, IReadOnlyList<CharacterChange> changes);
}
