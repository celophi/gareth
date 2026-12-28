namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestProductListEntryViewModel
{
    public required IReadOnlyList<object> Products { get; init; }

    public required int Welcome { get; init; }
}
