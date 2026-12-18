namespace Gareth.Api.Equipments;

public sealed record EquipmentRefineRequestViewModel(string? EquipmentId, IReadOnlyList<EquipmentRefineItemRequestViewModel>? Items);
