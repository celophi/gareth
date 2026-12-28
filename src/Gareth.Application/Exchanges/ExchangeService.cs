using Gareth.Application.Players;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Exchanges;

internal class ExchangeService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IExchangeService
{
    public Task<ExchangeOutcome> ExchangeAsync(UserId userId, long masterExchangeItemId, int count) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            var item = masterDataProvider.FindExchangeItem(masterExchangeItemId)
                ?? throw new GameException(GameErrorType.ExchangeInvalid, $"No MasterExchangeItem row has id {masterExchangeItemId}.");

            return player.Exchange(item, count, masterDataProvider, timeProvider.GetUtcNow());
        });
}
