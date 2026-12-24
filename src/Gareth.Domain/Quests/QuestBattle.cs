namespace Gareth.Domain.Quests;

public sealed record QuestBattle(long MasterQuestChapterId, IReadOnlyList<QuestEnemyDrops> Enemies, int ContinueCount = 0)
{
    public int PartyId { get; init; }

    public IReadOnlyList<long> BoostItemIds { get; init; } = [];

    public IReadOnlyList<QuestEnemy> Roster { get; init; } = [];

    public IReadOnlyList<QuestHelper> Helpers { get; init; } = [];

    public string CoopRoomId { get; init; } = string.Empty;

    public bool CanResume => Roster.Count > 0;

    public IReadOnlyList<long> DropsOf(long enemyId) =>
        Enemies.FirstOrDefault(enemy => enemy.EnemyId == enemyId)?.MasterQuestDropIds ?? [];
}
