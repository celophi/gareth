namespace Gareth.Api.MemoryGems;

public sealed record MemoryGemRefineRequestViewModel(string? MemoryGemId, IReadOnlyList<MemoryGemRefineItemRequestViewModel>? Items);
