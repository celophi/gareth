using Gareth.Application.Saving;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Players;

internal class PlayerChanges(IPlayerRepository playerRepository, IMasterDataProvider masterDataProvider, TimeProvider timeProvider) : IPlayerChanges
{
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

    private Task<T> SaveAsync<T>(UserId userId, Func<Player, (T Result, Player? ToSave)> change) =>
        SaveTries.RepeatAsync($"Player {userId.AccountNumber.Value}", async () =>
        {
            var player = await playerRepository.GetByNumberAsync(userId.AccountNumber) ?? throw new GameException(GameErrorType.PlayerNotFound);
            var (result, toSave) = change(player);

            return (result, toSave is null || await playerRepository.TryUpdateAsync(toSave));
        });

    private T Settle<T>(Player player, T result)
    {
        var missions = player.SettleMissions(masterDataProvider, timeProvider.GetUtcNow());

        return result is IReportsMissions<T> report ? report.WithMissions(missions) : result;
    }
}
