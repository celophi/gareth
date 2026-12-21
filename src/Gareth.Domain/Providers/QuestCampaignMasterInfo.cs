using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers;

public sealed record QuestCampaignMasterInfo(long MasterQuestEpisodeId, long MasterQuestChapterId, int ConsumeStaminaRatio, ReleaseWindow Release)
{
    public const int FullRatio = 10_000;
}
