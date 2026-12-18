namespace Gareth.Domain.Players;

public sealed record QuestEnemyDrops(long EnemyId, IReadOnlyList<long> MasterQuestDropIds);
