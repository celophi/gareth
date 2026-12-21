using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.MemoryGems;

public sealed record MemoryGemRefineRequestViewModel(string? MemoryGemId, IReadOnlyList<ItemStructViewModel>? Items);
