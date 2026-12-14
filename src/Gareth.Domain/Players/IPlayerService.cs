namespace Gareth.Domain.Players;

public interface IPlayerService
{
    Task<Player> EnrollAsync(string? xuid);

    Task<Player> GetAsync(string? userId);

    Task<UserStatus> GetStatusAsync(string? userId);
}
