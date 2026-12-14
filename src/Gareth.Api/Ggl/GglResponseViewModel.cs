namespace Gareth.Api.Ggl;

public record GglResponseViewModel
{
    public string Result { get; init; } = "OK";

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;
}
