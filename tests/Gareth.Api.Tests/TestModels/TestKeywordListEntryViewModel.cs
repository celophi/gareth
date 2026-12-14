namespace Gareth.Api.Tests.TestModels;

public record TestKeywordListEntryViewModel
{
    public string Timestamp { get; init; } = default!;

    public List<TestKeywordViewModel> Keywords { get; init; } = [];
}
