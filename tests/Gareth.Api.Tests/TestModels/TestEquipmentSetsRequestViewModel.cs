namespace Gareth.Api.Tests.TestModels;

public sealed record TestEquipmentSetsRequestViewModel
{
    public string? EquipmentId { get; set; }

    public bool? IsLocked { get; set; }

    public string? Hdr { get; set; }
}
