namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record MemoryGemDataModel
{
    public string MemoryGemId { get; init; } = string.Empty;

    public long MasterMemoryGemId { get; init; }

    public int Exp { get; init; }

    public int Level { get; init; } = 1;

    public int LimitBreakCount { get; init; }

    public string CharacterId { get; init; } = string.Empty;

    public bool IsLocked { get; init; }

    public long RegisteredAt { get; init; }
}
