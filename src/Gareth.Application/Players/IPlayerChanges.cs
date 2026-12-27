using Gareth.Domain.Players;

namespace Gareth.Application.Players;

public interface IPlayerChanges
{
    Task<T> ApplyAsync<T>(UserId userId, Func<Player, T> change, Func<T, bool>? isChanged = null);

    Task ApplyAsync(UserId userId, Action<Player> change);

    Task<Player> ReplaceAsync(UserId userId, Func<Player, Player> replace);
}
