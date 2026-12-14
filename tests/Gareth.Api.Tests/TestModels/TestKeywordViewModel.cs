namespace Gareth.Api.Tests.TestModels;

public record TestKeywordViewModel
{
    public int Id { get; init; }

    public int Type { get; init; }

    public int Rank { get; init; }

    public string Keyword { get; init; } = default!;
}
