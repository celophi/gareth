using Gareth.Application.Friends;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Home;

internal sealed class HomeService(
    IPlayerRepository playerRepository,
    IFriendService friendService,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IHomeService
{
    public async Task<HomeOverview> VisitAsync(UserId userId)
    {
        var player = await playerRepository.GetByNumberAsync(userId.AccountNumber) ?? throw new GameException(GameErrorType.PlayerNotFound);
        var now = timeProvider.GetUtcNow();

        return new HomeOverview(player.StatusAt(now, masterDataProvider), player.GiftsAt(now), await friendService.CheckInAsync(userId));
    }
}
