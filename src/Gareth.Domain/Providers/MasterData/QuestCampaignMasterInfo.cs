using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers.MasterData;

public sealed record QuestCampaignMasterInfo(
    long MasterQuestEpisodeId,
    long MasterQuestChapterId,
    int ConsumeStaminaRatio,
    ReleaseWindow Release,
    int DropTrialsRatio = QuestCampaignMasterInfo.FullRatio)
{
    public const int FullRatio = 10_000;
}
