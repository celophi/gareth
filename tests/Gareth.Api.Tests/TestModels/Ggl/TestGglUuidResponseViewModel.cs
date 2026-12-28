namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglUuidResponseViewModel
{
    public required string Result { get; init; }

    public required int Code { get; init; }

    public required string Message { get; init; }

    public required string Uuid { get; init; }
}
