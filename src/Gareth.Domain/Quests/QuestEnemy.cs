namespace Gareth.Domain.Quests;

public sealed record QuestEnemy(long EnemyId, long MasterQuestDropGroupId, long MasterEnemyId = 0, bool IsRandom = false, int AppearCount = 0);
