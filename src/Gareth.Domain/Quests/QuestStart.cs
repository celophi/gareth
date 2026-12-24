namespace Gareth.Domain.Quests;

public sealed record QuestStart(long MasterQuestChapterId, IReadOnlyList<QuestEnemy> Enemies, bool IsRetry)
{
    public IReadOnlyList<long> BoostItemIds { get; init; } = [];

    public IReadOnlyList<QuestHelper> Helpers { get; init; } = [];

    public string CoopRoomId { get; init; } = string.Empty;

    public bool IsCoop => CoopRoomId.Length > 0;
}
