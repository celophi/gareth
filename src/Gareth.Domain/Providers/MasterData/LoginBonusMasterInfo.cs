using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers.MasterData;

public sealed record LoginBonusMasterInfo(long MasterLoginBonusId, int TargetType, int TargetValue, int Laps, ReleaseWindow Release)
{
    public const int CameBackTargetType = 3;

    public bool Repeats => Laps == 0;

    public bool IsForReturningPlayers => TargetType == CameBackTargetType;
}
