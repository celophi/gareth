using Gareth.Domain.MemoryGems;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record MemoryGemStructViewModel(
    string MemoryGemId,
    long MasterMemoryGemId,
    int Exp,
    int Level,
    int LimitBreakCount,
    string CharacterId,
    bool IsLocked,
    GameTime RegisteredAt)
{
    public static MemoryGemStructViewModel From(MemoryGemRecord memoryGem) => new(
        memoryGem.MemoryGemId,
        memoryGem.MasterMemoryGemId,
        memoryGem.Exp,
        memoryGem.Level,
        memoryGem.LimitBreakCount,
        memoryGem.CharacterId,
        memoryGem.IsLocked,
        GameTime.Of(memoryGem.RegisteredAt));
}
