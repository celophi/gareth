using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers.MasterData;

public sealed record EventMasterInfo(
    long MasterEventId,
    long MasterQuestEpisodeId,
    int EventType,
    bool IsFullParty,
    ReleaseWindow Release,
    ReleaseWindow ResultRelease)
{
    public const int RankingType = 3;

    public bool IsRanking => EventType == RankingType;
}
