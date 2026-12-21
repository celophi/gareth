namespace Gareth.Domain.Providers;

public sealed record QuestBonusMasterInfo(long MasterCharacterId, int LimitBreakCount, int Ratio)
{
    public int Rate => Ratio - QuestCampaignMasterInfo.FullRatio;
}
