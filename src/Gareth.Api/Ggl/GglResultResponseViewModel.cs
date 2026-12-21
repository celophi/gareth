namespace Gareth.Api.Ggl;

public sealed record GglResultResponseViewModel
{
    public string Result { get; init; } = "OK";

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;
}
