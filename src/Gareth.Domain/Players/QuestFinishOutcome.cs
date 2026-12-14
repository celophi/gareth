using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed record QuestFinishOutcome(
    Player Player,
    QuestChapterView QuestChapter,
    bool IsFirstCleared,
    int UserExp,
    int UnitExp,
    int Lucre,
    IReadOnlyList<QuestRewardMasterInfo> ClearRewards,
    IReadOnlyList<QuestRewardMasterInfo> FirstClearRewards,
    IReadOnlyList<LotteryEquipmentRoll> LotteryEquipmentRolls);
