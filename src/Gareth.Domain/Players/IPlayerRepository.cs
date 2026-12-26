using Gareth.Domain.Friends;
using Gareth.Domain.Invites;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public interface IPlayerRepository
{
    Task<Player> AddIfAbsentAsync(Player player);

    Task<Player?> GetByNumberAsync(AccountNumber number);

    Task<bool> TryUpdateAsync(Player player);

    Task<IReadOnlyList<PlayerName>> ListNamesAsync();

    Task<IReadOnlyList<PlayerCard>> GetCardsAsync(IReadOnlyCollection<AccountNumber> numbers);

    Task<IReadOnlyList<PlayerCard>> ListTopRankCardsAsync(IReadOnlyCollection<AccountNumber> excluded, int count);

    Task<IReadOnlyList<PlayerCard>> ListCardsNearRankAsync(int rankLevel, IReadOnlyCollection<AccountNumber> excluded, int count);

    Task<IReadOnlyList<FriendHelperSheet>> GetHelperSheetsAsync(IReadOnlyCollection<AccountNumber> numbers);

    Task<HelperUseSheet?> GetHelperUseSheetAsync(AccountNumber number);

    Task<IReadOnlyList<RankingEntrant>> ListRankingEntrantsAsync(long masterEventId);

    Task<IReadOnlyList<Invitee>> ListInviteesAsync(AccountNumber inviter);
}
