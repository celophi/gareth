using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Application.Inventories;

public interface IItemService
{
    Task<ItemSale> SellAsync(UserId userId, Balance sold);
}
