namespace Gareth.Api.Quests;

public sealed record QuestFinishEnemyViewModel(long EnemyId, int? DefeatCount, int? Damage = null);
