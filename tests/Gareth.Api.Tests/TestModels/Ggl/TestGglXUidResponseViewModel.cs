using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglXUidResponseViewModel
{
    public string Result { get; init; } = default!;

    public int Code { get; init; }

    public string Message { get; init; } = default!;

    [JsonPropertyName("x_uid")]
    public string XUid { get; init; } = default!;

    [JsonPropertyName("x_app_id")]
    public string XAppId { get; init; } = default!;
}
