namespace Gareth.Api.Tests.TestModels.Equipments;

public sealed record TestEquipmentRefineRequestViewModel
{
    public string? EquipmentId { get; set; }

    public List<TestEquipmentRefineItemRequestViewModel>? Items { get; set; }

    public string? Hdr { get; set; }
}
