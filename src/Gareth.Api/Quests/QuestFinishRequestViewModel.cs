using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Quests;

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
    IReadOnlyList<QuestFinishSkillViewModel?>? ElementAttacks,
    int? QuestStage,
    RankingScoreDetailViewModel? RankingScoreDetail)
{
    public QuestPlay ToQuestPlay() => new(
        MasterQuestChapterId,
        IsCleared ?? false,
        ClearTime ?? 0,
        MasterTreasureChestIds ?? [],
        ItemStructViewModel.BalancesOf(ConsumeBattleItems),
        [
            .. (Enemies ?? [])
                .OfType<QuestFinishEnemyViewModel>()
                .Select(enemy => new QuestEnemyDefeat(enemy.EnemyId, enemy.DefeatCount ?? 0)),
        ],
        IsIgnoreExp ?? false,
        (Characters ?? []).Sum(character => character?.DeadCount ?? 0),
        (Skills ?? []).Sum(skill => skill?.Count ?? 0),
        (SpecialAttacks ?? []).Sum(specialAttack => specialAttack?.Count ?? 0),
        ComboMaxCount ?? 0,
        (Enemies ?? []).Select(enemy => enemy?.Damage ?? 0).DefaultIfEmpty(0).Max(),
        QuestStage ?? 0,
        (ElementAttacks ?? []).Sum(elementAttack => elementAttack?.Count ?? 0));
}
