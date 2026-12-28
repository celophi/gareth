using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int LoginDaysLimit = 9_999;

    public int LoginDays(IMasterDataProvider masterDataProvider) =>
        (int)LoginMissions(masterDataProvider)
            .Select(mission => _missionLog.StateOf(mission).Count)
            .DefaultIfEmpty()
            .Max();

    public bool EditLoginDays(BalanceEdit edit, IMasterDataProvider masterDataProvider)
    {
        var missions = LoginMissions(masterDataProvider);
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

        var counting = missions.FirstOrDefault(mission =>
            !_missionLog.IsReceived(mission.MasterMissionId)
            && (!mission.IsChained || _missionLog.IsReceived(mission.UnlockingTriggerId))) ?? missions[^1];
        _missionLog.CountUnseen(counting, edit.Amount - _missionLog.StateOf(counting).Count);

        return true;
    }

    private static List<MissionMasterInfo> LoginMissions(IMasterDataProvider masterDataProvider) =>
        [.. masterDataProvider.Missions
            .Where(mission => mission is { Category: MissionMasterInfo.NormalCategory, Type: MissionTypes.LoginCount, IsOutSinceLaunch: true })
            .OrderBy(mission => mission.Goal)];

    private void CountUnseenLoginDay(IReadOnlyList<MissionMasterInfo> available, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        foreach (var tile in masterDataProvider.Missions
            .Where(mission => mission.IsBingoLoginTile && mission.Release.IsOpenAt(now, Region) && !_missionLog.IsReceived(mission.MasterMissionId))
            .Except(available))
        {
            _missionLog.CountUnseen(tile, 1);
        }

        if (LoginMissions(masterDataProvider) is [.., var last] && _missionLog.IsReceived(last.MasterMissionId))
        {
            _missionLog.CountUnseen(last, 1);
        }
    }
}
