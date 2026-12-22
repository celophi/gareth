using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public interface IPlayerRepository
{
    Task<Player> AddIfAbsentAsync(Player player);

    Task<Player?> GetByNumberAsync(AccountNumber number);

    Task<bool> TryUpdateAsync(Player player);

    Task<IReadOnlyList<PlayerName>> ListNamesAsync();

    Task<IReadOnlyList<RankingEntrant>> ListRankingEntrantsAsync(long masterEventId);
}
