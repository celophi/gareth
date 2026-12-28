using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Maintenance;

public sealed record TestMaintenanceViewModel
{
    [JsonPropertyName("enabled")]
    public int Enabled { get; init; }

    [JsonPropertyName("start")]
    public double Start { get; init; }

    [JsonPropertyName("end")]
    public double End { get; init; }

    [JsonPropertyName("region")]
    public string Region { get; init; } = default!;

    [JsonPropertyName("cause")]
    public List<string> Cause { get; init; } = [];

    [JsonPropertyName("pass")]
    public List<string> Pass { get; init; } = [];

    [JsonPropertyName("pass_versions")]
    public List<string> PassVersions { get; init; } = [];

    [JsonPropertyName("target_platforms")]
    public List<string> TargetPlatforms { get; init; } = [];
}
