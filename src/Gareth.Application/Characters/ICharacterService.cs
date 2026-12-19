using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Application.Characters;

public interface ICharacterService
{
    Task<CharacterRefine> RefineAsync(string? userId, string characterId, IReadOnlyList<Balance> tomes);

    Task<CharacterRefine> RefineStatusAsync(string? userId, string characterId, IReadOnlyList<Balance> serums);

    Task<CharacterSet> SetAsync(string? userId, IReadOnlyList<CharacterChange> changes);
}
