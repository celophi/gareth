namespace Gareth.Api.Quests;

public sealed record AbyssStructViewModel(
    long MasterAbyssId = 0,
    bool IsChallenging = false,
    bool IsSectionStarted = false,
    int ClearedSectionQuestNumber = 0,
    int BossDamage = 0,
    int QuestStage = 0,
    long MaxMasterQuestChapterId = 0,
    long CursorMasterQuestChapterId = 0,
    int AbyssStartedAt = 0);
