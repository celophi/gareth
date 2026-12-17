using Gareth.Domain.Inventories;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record PointStructViewModel(long MasterPointId, int Quantity)
{
    public static PointStructViewModel From(Balance balance) => new(balance.MasterId, balance.Quantity);
}
