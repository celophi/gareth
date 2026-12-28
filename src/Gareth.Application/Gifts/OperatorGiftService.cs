using Gareth.Application.Players;
using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Gifts;

internal class OperatorGiftService(
    IPlayerChanges playerChanges,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IOperatorGiftService
{
    public IReadOnlyList<GiftChoice> ListChoices() => GiftChoices.At(masterDataProvider, timeProvider.GetUtcNow());

    public async Task<OperatorGiftDelivery> SendAsync(long userId, OperatorGift gift)
    {
        var player = UserId.From(userId) ?? throw new GameException(GameErrorType.PlayerNotFound, $"No player has user id {userId}.");
        await SendToAsync(player, gift);

        return new OperatorGiftDelivery(1, []);
    }

    public async Task<OperatorGiftDelivery> SendToEveryoneAsync(OperatorGift gift)
    {
        gift.EnsureCanBeSent(masterDataProvider, timeProvider.GetUtcNow());

        var players = await playerRepository.ListNamesAsync();
        List<long> missed = [];
        foreach (var player in players)
        {
            try
            {
                await SendToAsync(player.UserId, gift);
            }
            catch (GameException)
            {
                missed.Add(player.UserId.Value);
            }
        }

        return new OperatorGiftDelivery(players.Count - missed.Count, missed);
    }

    private Task SendToAsync(UserId userId, OperatorGift gift) =>
        playerChanges.ApplyAsync(userId, player => player.SendGift(gift, masterDataProvider, timeProvider.GetUtcNow()));
}
