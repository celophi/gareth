namespace Gareth.Api.Tests.TestModels.Equipments;

public sealed record TestEquipmentSellRequestViewModel
{
    public List<string>? EquipmentIds { get; set; }

    public string? Hdr { get; set; }
}
