namespace Gareth.Api.Tests.TestModels;

public record TestEquipmentSellRequestViewModel
{
    public List<string>? EquipmentIds { get; set; }

    public string? Hdr { get; set; }
}
