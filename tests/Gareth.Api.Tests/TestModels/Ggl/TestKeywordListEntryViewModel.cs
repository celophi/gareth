namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestKeywordListEntryViewModel
{
    public required string Timestamp { get; init; }

    public required IReadOnlyList<TestKeywordViewModel> Keywords { get; init; }
}
