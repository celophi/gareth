namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestGiftOptions
{
    public required IReadOnlyList<TestGiftOption> Gifts { get; init; }

    public required IReadOnlyList<TestGiftReasonOption> Reasons { get; init; }
}
