namespace Gareth.Domain.MemoryGems;

public sealed record MemoryGemRecord(
    string MemoryGemId,
    long MasterMemoryGemId,
    int Exp,
    int Level,
    int LimitBreakCount,
    string CharacterId,
    bool IsLocked,
    DateTimeOffset RegisteredAt)
{
    public bool IsWorn => CharacterId.Length > 0;
}
