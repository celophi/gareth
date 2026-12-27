using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Players;

internal class PlayerChanges(IPlayerRepository playerRepository, IMasterDataProvider masterDataProvider, TimeProvider timeProvider) : IPlayerChanges
{
    public const int MostTries = 3;

    public Task<T> ApplyAsync<T>(UserId userId, Func<Player, T> change, Func<T, bool>? isChanged = null) =>
        SaveAsync(userId, player =>
        {
            var result = Settle(player, change(player));

            return (result, isChanged?.Invoke(result) == false ? null : player);
        });

    public Task ApplyAsync(UserId userId, Action<Player> change) =>
        ApplyAsync(userId, player =>
        {
            change(player);

            return true;
        });

    public Task<Player> ReplaceAsync(UserId userId, Func<Player, Player> replace) =>
        SaveAsync(userId, player =>
        {
            var replacement = replace(player);

            return (Settle(replacement, replacement), replacement);
        });

    private async Task<T> SaveAsync<T>(UserId userId, Func<Player, (T Result, Player? ToSave)> change)
    {
        var number = userId.AccountNumber;
        for (var tries = 1; ; tries++)
        {
            var player = await playerRepository.GetByNumberAsync(number) ?? throw new GameException(GameErrorType.PlayerNotFound);
            var (result, toSave) = change(player);
            if (toSave is null || await playerRepository.TryUpdateAsync(toSave))
            {
                return result;
            }

            if (tries == MostTries)
            {
                throw new GameException(
                    GameErrorType.PlayerChangedConcurrently, $"Player {number.Value} was saved by another request {MostTries} times in a row.");
            }
        }
    }

    private T Settle<T>(Player player, T result)
    {
        var missions = player.SettleMissions(masterDataProvider, timeProvider.GetUtcNow());

        return result is IReportsMissions<T> report ? report.WithMissions(missions) : result;
    }
}
