using Gareth.Domain.Players;

namespace Gareth.Application.Players;

public interface IPlayerChanges
{
    Task<T> ApplyAsync<T>(string? userId, Func<Player, T> change, Func<T, bool>? isChanged = null);

    Task ApplyAsync(string? userId, Action<Player> change);
}
