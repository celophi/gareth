using Gareth.Domain.Inventories;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record ItemStructViewModel(long MasterItemId, int Quantity)
{
    public static ItemStructViewModel From(Balance balance) => new(balance.MasterId, balance.Quantity);

    public static IReadOnlyList<Balance> BalancesOf(IReadOnlyList<ItemStructViewModel>? items) =>
        [.. (items ?? []).Select(item => item.ToBalance())];

    public Balance ToBalance() => new(MasterItemId, Quantity);
}
