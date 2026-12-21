using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.LoginBonuses;

public interface ILoginBonusService
{
    Task<LoginBonusReceipt> ReceiveAsync(UserId userId, GameRegion? region);
}
