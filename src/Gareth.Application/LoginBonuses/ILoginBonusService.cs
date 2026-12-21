using Gareth.Domain.LoginBonuses;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.LoginBonuses;

public interface ILoginBonusService
{
    Task<LoginBonusReceipt> ReceiveAsync(string? userId, GameRegion? region);
}
