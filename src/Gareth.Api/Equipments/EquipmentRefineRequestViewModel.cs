using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Equipments;

public sealed record EquipmentRefineRequestViewModel(string? EquipmentId, IReadOnlyList<ItemStructViewModel>? Items);
