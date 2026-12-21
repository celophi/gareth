using Gareth.Application.Players;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Abysses;

internal class AbyssService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IAbyssService
{
    public Task<AbyssRecord> StartAsync(string? userId, long masterAbyssId) =>
        playerChanges.ApplyAsync(userId, player => player.StartAbyss(masterAbyssId, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<AbyssRecord> GiveUpAsync(string? userId, long masterAbyssId) =>
        playerChanges.ApplyAsync(userId, player => player.GiveUpAbyss(masterAbyssId, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<(AbyssRecord Abyss, int Gems)> RecoverAsync(string? userId, long masterAbyssId, int quantity) =>
        playerChanges.ApplyAsync(userId, player =>
            (player.RecoverAbyss(masterAbyssId, quantity, masterDataProvider, timeProvider.GetUtcNow()), player.Gems));
}
