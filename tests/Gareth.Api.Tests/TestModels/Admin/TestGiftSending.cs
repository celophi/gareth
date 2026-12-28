namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestGiftSending
{
    public required string Kind { get; init; }

    public required long ItemId { get; init; }

    public required int Count { get; init; }

    public required long MasterReasonId { get; init; }
}
