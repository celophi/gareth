using Gareth.Domain.Inventories;

namespace Gareth.Api.Protocol.ViewModels;

public record ItemStructViewModel(long MasterItemId, int Quantity)
{
    public static ItemStructViewModel From(Balance balance) => new(balance.MasterId, balance.Quantity);
}
