namespace Gareth.Domain.Players;

public sealed record PaidQuestDrops(long MasterQuestChapterId, IReadOnlyList<long> MasterQuestDropIds);
