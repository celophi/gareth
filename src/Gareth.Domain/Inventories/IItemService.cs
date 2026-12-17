namespace Gareth.Domain.Inventories;

public interface IItemService
{
    Task<ItemSale> SellAsync(string? userId, Balance sold);
}
