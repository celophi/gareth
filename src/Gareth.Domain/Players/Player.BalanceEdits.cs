using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public bool EditLucre(BalanceEdit edit) => _wallet.EditLucre(edit);

    public bool EditSpellShards(BalanceEdit edit) => _wallet.EditSpellShards(edit);

    public bool EditAllyEchoHarvestTickets(BalanceEdit edit) =>
        _wallet.EditItem(Balances.AllyEchoHarvestTicketItemId, edit, Balances.ItemLimit, GameErrorType.HarvestTicketBalanceInvalid);

    public bool EditFreeCrystals(BalanceEdit edit) => _wallet.EditGems(edit);

    public bool EditTraderPoints(long masterLotteryPointItemId, BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        var pointItem = masterDataProvider.LotteryPointItems.FirstOrDefault(item => item.MasterLotteryPointItemId == masterLotteryPointItemId)
            ?? throw new GameException(GameErrorType.TraderPointItemNotFound);

        return _wallet.EditItem(masterLotteryPointItemId, edit, pointItem.MaxLimit, GameErrorType.TraderPointBalanceInvalid);
    }

    public bool EditEventPoints(long masterPointId, BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        if (!masterDataProvider.EventPoints.Any(point => point.MasterPointId == masterPointId))
        {
            throw new GameException(GameErrorType.EventPointNotFound);
        }

        return _wallet.EditEventPoint(masterPointId, edit);
    }

    public bool EditUpgradeItem(long masterItemId, BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        var upgradeItem = masterDataProvider.UpgradeItems.FirstOrDefault(item => item.MasterItemId == masterItemId)
            ?? throw new GameException(GameErrorType.UpgradeItemNotFound);

        return _wallet.EditItem(masterItemId, edit, upgradeItem.MaxLimit, GameErrorType.UpgradeItemBalanceInvalid);
    }
}
