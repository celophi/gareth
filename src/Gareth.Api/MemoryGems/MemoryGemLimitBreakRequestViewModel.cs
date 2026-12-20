namespace Gareth.Api.MemoryGems;

public sealed record MemoryGemLimitBreakRequestViewModel(string? MemoryGemId, IReadOnlyList<string>? MemoryGemIds);
