using Gareth.Application.Inventories;
using Gareth.Domain.Inventories;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AccountBalanceMapping
{
    public static BalanceEdit ToEdit(this AccountBalanceChange change) => new(change.ExpectedAmount, change.Amount);

    public static AccountBalanceSummary ToSummary(this PlayerBalances balances) =>
        new(balances.UserId, balances.Name, balances.Lucre, balances.FreeCrystals)
        {
            PlayerVersion = balances.PlayerVersion,
            SpellShards = balances.SpellShards,
            AllyEchoHarvestTickets = balances.AllyEchoHarvestTickets,
            LoginDays = balances.LoginDays,
            TraderPoints =
            [
                .. balances.TraderPoints.Select(point => new TraderPointSummary(
                    point.MasterLotteryPointItemId,
                    HarvestNames.Of(point.ReleaseLabel, point.MasterLotteryPointItemId),
                    point.Quantity,
                    point.Limit,
                    point.IsOpen)),
            ],
            EventPoints =
            [
                .. balances.EventPoints.Select(point => new EventPointSummary(
                    point.MasterPointId,
                    EventPointNames.Of(point.MasterPointId),
                    point.Quantity,
                    point.Limit,
                    point.IsOpen)),
            ],
            UpgradeItems =
            [
                .. balances.UpgradeItems
                    .Select(item => (Item: item, Name: UpgradeItemNames.Of(item.MasterItemId)))
                    .OrderBy(named => named.Name.Position)
                    .ThenBy(named => named.Item.MasterItemId)
                    .Select(named => new UpgradeItemSummary(
                        named.Item.MasterItemId,
                        named.Name.Name,
                        named.Name.Category,
                        named.Item.Quantity,
                        named.Item.Limit,
                        named.Item.IsOpen)),
            ],
        };
}
