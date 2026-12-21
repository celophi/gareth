namespace Gareth.Domain.Quests;

public sealed record QuestEnemyDrops(long EnemyId, IReadOnlyList<long> MasterQuestDropIds);
