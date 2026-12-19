namespace Gareth.Domain.Players;

public sealed record QuestBattle(long MasterQuestChapterId, IReadOnlyList<QuestEnemyDrops> Enemies, int ContinueCount = 0)
{
    public IReadOnlyList<long> DropsOf(long enemyId) =>
        Enemies.FirstOrDefault(enemy => enemy.EnemyId == enemyId)?.MasterQuestDropIds ?? [];
}
