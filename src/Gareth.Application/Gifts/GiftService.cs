using Gareth.Application.Players;
using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Gifts;

internal class GiftService(
    IPlayerChanges playerChanges,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IGiftService
{
    public async Task<IReadOnlyList<GiftRecord>> ListAsync(UserId userId)
    {
        var player = await playerRepository.GetByNumberAsync(userId.AccountNumber) ?? throw new GameException(GameErrorType.PlayerNotFound);

        return player.GiftsAt(timeProvider.GetUtcNow());
    }

    public Task<GiftReceipt> ReceiveAsync(UserId userId, IReadOnlyList<string> giftIds) =>
        playerChanges.ApplyAsync(userId, player => player.ReceiveGifts(giftIds, masterDataProvider, timeProvider.GetUtcNow()), receipt => receipt.ReceivedGifts.Count > 0);

    public Task<(UserStatus UserStatus, int Gems)> ExtendAsync(UserId userId, int extendsType) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            var now = timeProvider.GetUtcNow();
            player.ExtendPossession(extendsType, masterDataProvider, now);

            return (player.StatusAt(now, masterDataProvider), player.Gems);
        });
}
