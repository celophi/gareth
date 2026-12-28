namespace Gareth.Domain.Providers.MasterData;

public sealed record QuestTimeRankMasterInfo(
    long MasterQuestTimeRankId,
    int RankSTime,
    int RankATime,
    int RankBTime,
    int RankSBonusRate = 0,
    int RankABonusRate = 0,
    int RankBBonusRate = 0)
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

    public int BonusRateOf(int rank) => rank switch
    {
        RankS => RankSBonusRate,
        RankA => RankABonusRate,
        RankB => RankBBonusRate,
        _ => 0,
    };
}
