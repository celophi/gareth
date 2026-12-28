namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestSupportPartySlotViewModel
{
    public required int Attribute { get; init; }

    public required string CharacterId { get; init; }

    public required long Score { get; init; }
}
