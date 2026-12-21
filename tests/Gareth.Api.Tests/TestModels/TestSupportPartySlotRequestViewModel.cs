namespace Gareth.Api.Tests.TestModels;

public sealed record TestSupportPartySlotRequestViewModel
{
    public int? Attribute { get; set; }

    public string? CharacterId { get; set; }

    public long? Score { get; set; }
}
