using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers.MasterData;

public sealed record AbyssMasterInfo(
    long MasterAbyssId,
    long MasterQuestEpisodeId,
    int TopFloorNumber,
    int TopSectionNumber,
    int MaxChallengeCount,
    int MaxRecoveryChallengeCount,
    int DefaultCharacterUseCount,
    ReleaseWindow Release)
{
    public int FloorsPerSection => TopSectionNumber > 0 ? Math.Max(1, TopFloorNumber / TopSectionNumber) : TopFloorNumber;
}
