namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglResultResponseViewModel
{
    public required string Result { get; init; }

    public required int Code { get; init; }

    public required string Message { get; init; }
}
