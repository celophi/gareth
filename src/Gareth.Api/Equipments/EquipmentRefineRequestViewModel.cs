namespace Gareth.Api.Equipments;

public record EquipmentRefineRequestViewModel(string? EquipmentId, IReadOnlyList<EquipmentRefineItemRequestViewModel>? Items);
