namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestSupportPartyViewModel
{
    public required IReadOnlyList<TestSupportPartySlotViewModel> Slots { get; init; }
}
