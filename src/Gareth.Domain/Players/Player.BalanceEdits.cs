using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private const long FirstNormalLoginMissionId = 8001010001;

    public const int LoginDaysLimit = 9_999;

    public bool EditLucre(BalanceEdit edit) => _wallet.EditLucre(edit);

    public bool EditSpellShards(BalanceEdit edit) => _wallet.EditSpellShards(edit);

    public bool EditAllyEchoHarvestTickets(BalanceEdit edit) =>
        _wallet.EditItem(Balances.AllyEchoHarvestTicketItemId, edit, Balances.ItemLimit, GameErrorType.HarvestTicketBalanceInvalid);

    public bool EditFreeCrystals(BalanceEdit edit) => _wallet.EditGems(edit);

    public int LoginDays(IMasterDataProvider masterDataProvider) =>
        (int)LifetimeLoginMissions(masterDataProvider)
            .Select(mission => _missionLog.StateOf(mission).Count)
            .DefaultIfEmpty()
            .Max();

    public bool EditLoginDays(BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        var missions = LifetimeLoginMissions(masterDataProvider);
        if (missions.Count == 0)
        {
            throw new GameException(GameErrorType.MasterDataMissing);
        }

        var current = LoginDays(masterDataProvider);
        if (!edit.Changes(current, LoginDaysLimit, GameErrorType.LoginDaysInvalid))
        {
            return false;
        }

        if (edit.Amount < current)
        {
            throw new GameException(GameErrorType.LoginDaysInvalid);
        }

        var target = missions.FirstOrDefault(mission =>
            !_missionLog.IsReceived(mission.MasterMissionId)
            && (!mission.IsChained || _missionLog.IsReceived(mission.UnlockingTriggerId))) ?? missions[^1];
        _missionLog.RaiseLoginDays(target, edit.Amount);
        return true;
    }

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

    private static IReadOnlyList<MissionMasterInfo> LifetimeLoginMissions(IMasterDataProvider masterDataProvider)
    {
        var missions = new List<MissionMasterInfo>();
        var seen = new HashSet<long>();
        MissionMasterInfo? current = masterDataProvider.FindMission(FirstNormalLoginMissionId);

        while (current is { Category: MissionMasterInfo.NormalCategory, Type: MissionTypes.LoginCount }
               && seen.Add(current.MasterMissionId))
        {
            missions.Add(current);
            current = masterDataProvider.Missions.FirstOrDefault(mission =>
                mission.Category == MissionMasterInfo.NormalCategory
                && mission.Type == MissionTypes.LoginCount
                && mission.UnlockingTriggerId == current.MasterMissionId);
        }

        return missions;
    }
}
