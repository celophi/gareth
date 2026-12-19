namespace Gareth.Domain.Providers;

public sealed record LotteryRewardMasterInfo(long MasterLotteryRewardId, int LotteryRewardType, long LotteryRewardId)
{
    public const int CharacterRewardType = 3;

    public const int MemoryGemRewardType = 4;

    public bool IsCharacter => LotteryRewardType == CharacterRewardType;

    public bool IsMemoryGem => LotteryRewardType == MemoryGemRewardType;
}
