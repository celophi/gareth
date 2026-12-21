using Gareth.Domain.Exchanges;
using Gareth.Domain.Players;

namespace Gareth.Application.Exchanges;

public interface IExchangeService
{
    Task<ExchangeOutcome> ExchangeAsync(UserId userId, long masterExchangeItemId, int count);
}
