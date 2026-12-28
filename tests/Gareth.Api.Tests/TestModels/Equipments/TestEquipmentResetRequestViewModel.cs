namespace Gareth.Api.Tests.TestModels.Equipments;

public sealed record TestEquipmentResetRequestViewModel
{
    public string? EquipmentId { get; set; }

    public string? Hdr { get; set; }
}
