using Gareth.Application.Players;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.LoginBonuses;

internal class LoginBonusService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : ILoginBonusService
{
    public async Task<LoginBonusReceipt> ReceiveAsync(string? userId, GameRegion? region)
    {
        var player = await playerService.GetAsync(userId);
        var receipt = player.ReceiveLoginBonuses(masterDataProvider, region, timeProvider.GetUtcNow());

        if (receipt.IsReceived)
        {
            await playerRepository.UpdateAsync(player);
        }

        return receipt;
    }
}
