namespace Gareth.Api.Tests.TestModels;

public record TestEquipmentSetsRequestViewModel
{
    public string? EquipmentId { get; set; }

    public bool? IsLocked { get; set; }

    public string? Hdr { get; set; }
}
