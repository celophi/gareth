using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestClientIdRequestViewModel
{
    [JsonPropertyName("x_uid")]
    public string? XUid { get; set; }

    [JsonPropertyName("hdr")]
    public string? Hdr { get; set; }
}
