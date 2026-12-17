namespace Gareth.Api.Ggl;

public sealed record GglUuidResponseViewModel(string Uuid)
{
    public string Result { get; init; } = "OK";

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;

    public string Uuid { get; init; } = Uuid;
}
