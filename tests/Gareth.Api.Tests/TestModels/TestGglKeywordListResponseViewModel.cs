namespace Gareth.Api.Tests.TestModels;

public sealed record TestGglKeywordListResponseViewModel
{
    public string Result { get; init; } = default!;

    public int Code { get; init; }

    public string Message { get; init; } = default!;

    public TestKeywordListEntryViewModel Entry { get; init; } = default!;
}
