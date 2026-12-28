namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestRestrictionEntryViewModel
{
    public required IReadOnlyList<string> Restriction { get; init; }
}
