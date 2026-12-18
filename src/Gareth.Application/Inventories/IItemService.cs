using Gareth.Domain.Inventories;

namespace Gareth.Application.Inventories;

public interface IItemService
{
    Task<ItemSale> SellAsync(string? userId, Balance sold);
}
