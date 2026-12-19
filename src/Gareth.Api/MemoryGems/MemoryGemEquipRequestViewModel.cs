namespace Gareth.Api.MemoryGems;

public sealed record MemoryGemEquipRequestViewModel(
    IReadOnlyList<MemoryGemEquipCharacterRequestViewModel>? Characters,
    IReadOnlyList<MemoryGemEquipGemRequestViewModel>? MemoryGems);
