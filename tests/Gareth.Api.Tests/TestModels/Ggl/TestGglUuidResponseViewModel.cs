namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglUuidResponseViewModel
{
    public string Result { get; init; } = default!;

    public int Code { get; init; }

    public string Message { get; init; } = default!;

    public string Uuid { get; init; } = default!;
}
