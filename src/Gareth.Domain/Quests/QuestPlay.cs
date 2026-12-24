using Gareth.Domain.Inventories;
using Gareth.Domain.Rankings;

namespace Gareth.Domain.Quests;

public sealed record QuestPlay(
    long MasterQuestChapterId,
    bool IsCleared,
    int ClearTime,
    IReadOnlyList<long> OpenedTreasureChestIds,
    IReadOnlyList<Balance> UsedItems,
    IReadOnlyList<QuestEnemyDefeat> DefeatedEnemies,
    bool IsIgnoreExp = false,
    int KnockOuts = 0,
    int SkillCount = 0,
    int SpecialAttackCount = 0,
    int MaxCombo = 0,
    int BossDamage = 0,
    int QuestStage = 0,
    int ElementAttackCount = 0)
{
    public RankingScore? RankingScore { get; init; }

    public bool IsCoop { get; init; }
}
