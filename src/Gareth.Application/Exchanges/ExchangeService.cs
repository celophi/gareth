using Gareth.Application.Players;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Exchanges;

internal class ExchangeService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IExchangeService
{
    public async Task<ExchangeOutcome> ExchangeAsync(string? userId, long masterExchangeItemId, int count)
    {
        var player = await playerService.GetAsync(userId);
        var item = masterDataProvider.FindExchangeItem(masterExchangeItemId)
            ?? throw new GameException(GameErrorType.ExchangeInvalid, $"No MasterExchangeItem row has id {masterExchangeItemId}.");

        var outcome = player.Exchange(item, count, masterDataProvider, timeProvider.GetUtcNow());
        await playerRepository.UpdateAsync(player);

        return outcome;
    }
}
