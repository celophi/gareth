namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestMultiPartySlotViewModel
{
    public required string CharacterId { get; init; }

    public required long Score { get; init; }
}
