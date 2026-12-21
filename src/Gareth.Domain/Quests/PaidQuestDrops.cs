namespace Gareth.Domain.Quests;

public sealed record PaidQuestDrops(long MasterQuestChapterId, IReadOnlyList<long> MasterQuestDropIds);
