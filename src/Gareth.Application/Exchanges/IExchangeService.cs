using Gareth.Domain.Exchanges;

namespace Gareth.Application.Exchanges;

public interface IExchangeService
{
    Task<ExchangeOutcome> ExchangeAsync(string? userId, long masterExchangeItemId, int count);
}
