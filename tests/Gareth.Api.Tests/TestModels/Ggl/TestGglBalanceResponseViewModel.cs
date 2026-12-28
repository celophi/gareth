namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglBalanceResponseViewModel
{
    public string Result { get; init; } = default!;

    public int Code { get; init; }

    public string Message { get; init; } = default!;

    public TestBalanceEntryViewModel Entry { get; init; } = default!;
}
