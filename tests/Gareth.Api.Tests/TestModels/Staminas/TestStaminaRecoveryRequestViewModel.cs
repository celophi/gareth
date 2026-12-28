namespace Gareth.Api.Tests.TestModels.Staminas;

public sealed record TestStaminaRecoveryRequestViewModel
{
    public int StaminaRecoveryType { get; set; }

    public long MasterItemId { get; set; }

    public int Quantity { get; set; }

    public int RecoveryCount { get; set; }

    public string? Hdr { get; set; }
}
