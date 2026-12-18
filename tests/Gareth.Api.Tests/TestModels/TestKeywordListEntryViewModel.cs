namespace Gareth.Api.Tests.TestModels;

public sealed record TestKeywordListEntryViewModel
{
    public string Timestamp { get; init; } = default!;

    public List<TestKeywordViewModel> Keywords { get; init; } = [];
}
