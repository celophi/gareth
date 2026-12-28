namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestGiftReasonOption
{
    public required long MasterReasonId { get; init; }

    public required string Text { get; init; }
}
