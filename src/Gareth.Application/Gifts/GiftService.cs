using Gareth.Application.Players;
using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Gifts;

internal class GiftService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IGiftService
{
    public Task<GiftReceipt> ReceiveAsync(string? userId, IReadOnlyList<string> giftIds) =>
        playerChanges.ApplyAsync(userId, player => player.ReceiveGifts(giftIds, masterDataProvider, timeProvider.GetUtcNow()), receipt => receipt.ReceivedGifts.Count > 0);

    public Task<Player> ExtendAsync(string? userId, int extendsType) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.ExtendPossession(extendsType, masterDataProvider);

            return player;
        });
}
