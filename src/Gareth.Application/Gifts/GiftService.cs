using Gareth.Application.Players;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Gifts;

internal class GiftService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IGiftService
{
    public async Task<GiftReceipt> ReceiveAsync(string? userId, IReadOnlyList<string> giftIds)
    {
        var player = await playerService.GetAsync(userId);
        var receipt = player.ReceiveGifts(giftIds, masterDataProvider, timeProvider.GetUtcNow());

        if (receipt.ReceivedGifts.Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return receipt;
    }

    public async Task<Player> ExtendAsync(string? userId, int extendsType)
    {
        var player = await playerService.GetAsync(userId);
        player.ExtendPossession(extendsType, masterDataProvider);
        await playerRepository.UpdateAsync(player);

        return player;
    }
}
