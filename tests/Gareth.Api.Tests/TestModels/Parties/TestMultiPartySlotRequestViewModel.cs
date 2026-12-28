namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestMultiPartySlotRequestViewModel
{
    public string? CharacterId { get; set; }

    public long? Score { get; set; }
}
