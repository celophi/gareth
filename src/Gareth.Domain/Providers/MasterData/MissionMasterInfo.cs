using Gareth.Domain.Missions;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers.MasterData;

public sealed record MissionMasterInfo(
    long MasterMissionId,
    int Category,
    int Type,
    long UnlockingTriggerId,
    int Goal,
    string ConditionValueA,
    string ConditionValueB,
    long MasterRewardGroupId,
    int Point,
    ReleaseWindow Release)
{
    public const int NormalCategory = 1;

    public const int DailyCategory = 2;

    public const int EventCategory = 3;

    public const int BeginnerCategory = 4;

    public const int BingoCategory = 5;

    public const int EventBingoCategory = 6;

    public bool IsDaily => Category == DailyCategory;

    public bool IsBingoCell => Category is BingoCategory or EventBingoCategory;

    public bool IsBingoLoginTile => IsBingoCell && Type == MissionTypes.LoginCount;

    public bool IsOutSinceLaunch => Release.OpenAt is null;

    public bool IsChained => UnlockingTriggerId != 0;

    public IReadOnlyList<long> TargetIdsA =>
        [.. ConditionValueA.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(text => long.TryParse(text, out var id) ? id : 0)
            .Where(id => id != 0)];

    public long ConditionA => TargetIdsA is [var first, ..] ? first : 0;

    public long ConditionB => long.TryParse(ConditionValueB, out var value) ? value : 0;
}
