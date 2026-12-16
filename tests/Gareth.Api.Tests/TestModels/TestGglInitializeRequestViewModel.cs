using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels;

public record TestGglInitializeRequestViewModel
{
    [JsonPropertyName("device_id")]
    public string? DeviceId { get; set; }

    [JsonPropertyName("token")]
    public string? Token { get; set; }
}
