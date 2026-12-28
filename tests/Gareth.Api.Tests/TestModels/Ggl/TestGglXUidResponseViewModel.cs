using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglXUidResponseViewModel
{
    public required string Result { get; init; }

    public required int Code { get; init; }

    public required string Message { get; init; }

    [JsonPropertyName("x_uid")]
    public required string XUid { get; init; }

    [JsonPropertyName("x_app_id")]
    public required string XAppId { get; init; }
}
