namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglFailureResponseViewModel
{
    public required int Code { get; init; }

    public required string Message { get; init; }
}
