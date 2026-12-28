namespace Gareth.Api.Tests.TestModels.ErrorHandling;

public sealed record TestClientErrorResponseViewModel
{
    public required int Code { get; init; }

    public required string Type { get; init; }

    public required string Title { get; init; }

    public required string? Detail { get; init; }
}
