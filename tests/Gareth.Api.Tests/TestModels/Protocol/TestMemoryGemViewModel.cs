namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestMemoryGemViewModel
{
    public required string MemoryGemId { get; init; }

    public required long MasterMemoryGemId { get; init; }

    public required int Exp { get; init; }

    public required int Level { get; init; }

    public required int LimitBreakCount { get; init; }

    public required string CharacterId { get; init; }

    public required bool IsLocked { get; init; }

    public required long RegisteredAt { get; init; }
}
