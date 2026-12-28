namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestKeywordViewModel
{
    public required int Id { get; init; }

    public required int Type { get; init; }

    public required int Rank { get; init; }

    public required string Keyword { get; init; }
}
