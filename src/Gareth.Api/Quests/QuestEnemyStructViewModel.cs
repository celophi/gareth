using Gareth.Domain.Quests;

namespace Gareth.Api.Quests;

public sealed record QuestEnemyStructViewModel(
    long EnemyId,
    long MasterEnemyId,
    long MasterQuestDropGroupId,
    IReadOnlyList<long> MasterQuestDropIds,
    int Damage,
    bool IsRandom,
    int AppearCount,
    int DefeatCount)
{
    public static QuestEnemyStructViewModel From(QuestEnemy enemy, IReadOnlyList<long> masterQuestDropIds) => new(
        enemy.EnemyId, enemy.MasterEnemyId, enemy.MasterQuestDropGroupId, masterQuestDropIds, 0, enemy.IsRandom, enemy.AppearCount, 0);
}
