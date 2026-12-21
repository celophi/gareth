using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record AbyssStructViewModel(
    long MasterAbyssId,
    bool IsChallenging,
    bool IsSectionStarted,
    int ClearedSectionQuestNumber,
    int BossDamage,
    int QuestStage,
    long MaxMasterQuestChapterId,
    long CursorMasterQuestChapterId,
    int AbyssStartedAt)
{
    public static AbyssStructViewModel From(AbyssRecord abyss) => new(
        abyss.MasterAbyssId,
        abyss.IsChallenging,
        abyss.IsSectionStarted,
        abyss.ClearedSectionQuestNumber,
        abyss.BossDamage,
        abyss.QuestStage,
        abyss.MaxMasterQuestChapterId,
        abyss.CursorMasterQuestChapterId,
        (int)(abyss.StartedAt?.ToUnixTimeSeconds() ?? 0));
}
