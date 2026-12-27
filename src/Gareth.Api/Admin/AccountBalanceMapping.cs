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
                    $"{EventNames.Of(point.ReleaseLabel)} {(point.IsHard ? "High Level EP" : "EP")}",
                    point.Quantity,
                    point.Limit,
                    point.IsOpen)),
            ],
            UpgradeItems =
            [
                .. balances.UpgradeItems.Select(item => new UpgradeItemSummary(
                    item.MasterItemId,
                    UpgradeItemNames.Of(item.MasterItemId),
                    UpgradeItemNames.CategoryOf(item.MasterItemId),
                    item.Quantity,
                    item.Limit,
                    item.IsOpen)),
            ],
        };
}
