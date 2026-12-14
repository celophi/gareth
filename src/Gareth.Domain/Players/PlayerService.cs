using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

internal class PlayerService(
    IPlayerRepository playerRepository,
    IDeviceAccountRepository deviceAccountRepository,
    TimeProvider timeProvider) : IPlayerService
{
    public async Task<Player> EnrollAsync(string? xuid)
    {
        var account = await deviceAccountRepository.GetByNumberAsync(XUid.Parse(xuid).AccountNumber)
            ?? throw new GameException(GameErrorType.AccountNotFound);

        return await playerRepository.AddIfAbsentAsync(Player.Enroll(account.Number, timeProvider.GetUtcNow()));
    }

    public async Task<Player> GetAsync(string? userId) =>
        await playerRepository.GetByNumberAsync(UserId.Parse(userId).AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);

    public async Task<UserStatus> GetStatusAsync(string? userId) =>
        (await GetAsync(userId)).StatusAt(timeProvider.GetUtcNow());
}
