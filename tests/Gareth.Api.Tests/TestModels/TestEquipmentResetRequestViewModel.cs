namespace Gareth.Api.Tests.TestModels;

public sealed record TestEquipmentResetRequestViewModel
{
    public string? EquipmentId { get; set; }

    public string? Hdr { get; set; }
}
