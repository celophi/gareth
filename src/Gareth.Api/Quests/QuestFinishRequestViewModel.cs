using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Quests;

public sealed record QuestFinishRequestViewModel(
    long MasterQuestChapterId,
    bool? IsCleared,
    int? ClearTime,
    IReadOnlyList<ItemStructViewModel>? ConsumeBattleItems,
    IReadOnlyList<long>? MasterTreasureChestIds,
    IReadOnlyList<QuestFinishEnemyViewModel?>? Enemies,
    bool? IsIgnoreExp,
    IReadOnlyList<QuestFinishCharacterViewModel?>? Characters,
    int? ComboMaxCount,
    IReadOnlyList<QuestFinishSkillViewModel?>? Skills,
    IReadOnlyList<QuestFinishSkillViewModel?>? SpecialAttacks,
    int? QuestStage,
    RankingScoreDetailViewModel? RankingScoreDetail);
