namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestPartySlotViewModel
{
    public required string MainCharacterId { get; init; }

    public required string SubCharacterId { get; init; }

    public required long MainScore { get; init; }

    public required long SubScore { get; init; }
}
