using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Gifts;

public static class GiftReasons
{
    public const long OverPossession = 430000000001;

    public const long TreasureChest = 430000150000;

    public const long NormalMission = 430000210000;

    public const long BeginnerMission = 430000210001;

    public const long DailyMission = 430000210002;

    public const long EventMission = 430000210003;

    public const long MissionPoints = 430000210004;

    public const long BingoMission = 430000210005;

    public const long StandardLoginBonus = 430000510000;

    public const long SpecialLoginBonus = 430000510001;

    public const long PreRegistration = 430000510002;

    public const long Ranking = 430000540000;

    public const long InviteConditionCleared = 430000620000;

    public const long InviteCodeEntered = 430000620001;

    public const long Reward = 430000000002;

    public const long ProductionTeam = 430000560000;

    public const long IssueResolved = 430000900000;

    public const long MaintenanceCompleted = 430000900001;

    public static IReadOnlyList<long> OfOperator { get; } = [ProductionTeam, Reward, IssueResolved, MaintenanceCompleted];

    public static long OfMission(MissionMasterInfo mission) => mission.Category switch
    {
        MissionMasterInfo.DailyCategory => DailyMission,
        MissionMasterInfo.EventCategory => EventMission,
        MissionMasterInfo.BeginnerCategory => BeginnerMission,
        MissionMasterInfo.BingoCategory or MissionMasterInfo.EventBingoCategory => BingoMission,
        _ => NormalMission,
    };
}
