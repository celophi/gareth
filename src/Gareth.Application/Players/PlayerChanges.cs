using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Players;

internal class PlayerChanges(IPlayerRepository playerRepository, IMasterDataProvider masterDataProvider, TimeProvider timeProvider) : IPlayerChanges
{
    public const int MostTries = 3;

    public async Task<T> ApplyAsync<T>(UserId userId, Func<Player, T> change, Func<T, bool>? isChanged = null)
    {
        var number = userId.AccountNumber;
        for (var tries = 1; ; tries++)
        {
            var (result, isSaved) = await TryApplyAsync(number, change, isChanged);
            if (isSaved)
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

    public Task ApplyAsync(UserId userId, Action<Player> change) =>
        ApplyAsync(userId, player =>
        {
            change(player);

            return true;
        });

    private async Task<(T Result, bool IsSaved)> TryApplyAsync<T>(AccountNumber number, Func<Player, T> change, Func<T, bool>? isChanged)
    {
        var player = await playerRepository.GetByNumberAsync(number) ?? throw new GameException(GameErrorType.PlayerNotFound);
        var result = Settle(player, change(player));

        return (result, isChanged?.Invoke(result) == false || await playerRepository.TryUpdateAsync(player));
    }

    private T Settle<T>(Player player, T result)
    {
        if (result is IReportsMissions<T> report)
        {
            return report.WithMissions(player.SettleMissions(masterDataProvider, timeProvider.GetUtcNow()));
        }

        return player.HasMissionsToSettle
            ? throw new InvalidOperationException($"{typeof(T).Name} counts toward missions, so it must report them: implement IReportsMissions.")
            : result;
    }
}
