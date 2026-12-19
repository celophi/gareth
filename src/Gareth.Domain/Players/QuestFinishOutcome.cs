using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed record QuestFinishOutcome(
    Player Player,
    QuestChapterView QuestChapter,
    bool IsFirstCleared,
    int UserExp,
    int UnitExp,
    int Lucre,
    IReadOnlyList<QuestRewardMasterInfo> ClearRewards,
    GrantedRewards Granted,
    IReadOnlyList<long> DropRewardIds,
    IReadOnlyList<CharacterRecord> GrownCharacters,
    IReadOnlyList<long> NewQuestMissionIds);
