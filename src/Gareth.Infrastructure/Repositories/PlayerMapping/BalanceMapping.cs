using Gareth.Domain.Inventories;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class BalanceMapping
{
    public static List<BalanceDataModel> ToData(Balances balances) => ToData(balances.All);

    public static List<BalanceDataModel> ToData(IReadOnlyList<Balance> balances) =>
        [.. balances.Select(balance => new BalanceDataModel { MasterId = balance.MasterId, Quantity = balance.Quantity })];

    public static Balance BalanceOf(BalanceDataModel balance) => new(balance.MasterId, balance.Quantity);
}
