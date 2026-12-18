namespace Gareth.Api.Ggl;

public sealed record GglXUidResponseViewModel(string XUid, string XAppId)
{
    public string Result { get; init; } = "OK";

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;

    public string XUid { get; init; } = XUid;

    public string XAppId { get; init; } = XAppId;
}
