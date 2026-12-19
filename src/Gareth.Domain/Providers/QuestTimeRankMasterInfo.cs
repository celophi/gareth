namespace Gareth.Domain.Providers;

public sealed record QuestTimeRankMasterInfo(
    long MasterQuestTimeRankId,
    int RankSTime,
    int RankATime,
    int RankBTime)
{
    public const int RankS = 4;
    public const int RankA = 3;
    public const int RankB = 2;
    public const int RankC = 1;

    public int RankOf(int clearTime) => clearTime switch
    {
        _ when clearTime <= RankSTime => RankS,
        _ when clearTime <= RankATime => RankA,
        _ when clearTime <= RankBTime => RankB,
        _ => RankC,
    };
}
