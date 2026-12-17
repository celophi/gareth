namespace Gareth.Api.Tests.TestModels;

public record TestEquipmentEquipRequestViewModel
{
    public List<TestEquipmentWearerRequestViewModel>? Equipments { get; set; }

    public string? Hdr { get; set; }
}
