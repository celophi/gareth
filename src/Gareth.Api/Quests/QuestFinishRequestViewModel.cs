using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;

namespace Gareth.Api.Quests;

public sealed record QuestFinishRequestViewModel(
    long MasterQuestChapterId,
    bool? IsCleared,
    int? ClearTime,
    IReadOnlyList<QuestUsedItemViewModel>? ConsumeBattleItems,
    IReadOnlyList<long>? MasterTreasureChestIds,
    IReadOnlyList<QuestFinishEnemyViewModel?>? Enemies,
    bool? IsIgnoreExp,
    IReadOnlyList<QuestFinishCharacterViewModel?>? Characters,
    int? ComboMaxCount,
    IReadOnlyList<QuestFinishSkillViewModel?>? Skills,
    IReadOnlyList<QuestFinishSkillViewModel?>? SpecialAttacks,
    int? QuestStage,
    RankingScoreDetailViewModel? RankingScoreDetail,
    string? Hdr);
