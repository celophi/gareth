using Gareth.Application.Players;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.LoginBonuses;

internal class LoginBonusService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : ILoginBonusService
{
    public Task<LoginBonusReceipt> ReceiveAsync(UserId userId, GameRegion? region) =>
        playerChanges.ApplyAsync(userId, player => player.ReceiveLoginBonuses(masterDataProvider, region, timeProvider.GetUtcNow()), receipt => receipt.IsReceived);
}
