using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Maintenance;

public sealed record TestMaintenanceViewModel
{
    public required int Enabled { get; init; }

    public required double Start { get; init; }

    public required double End { get; init; }

    public required string Region { get; init; }

    public required IReadOnlyList<string> Cause { get; init; }

    [JsonPropertyName("pass")]
    public required IReadOnlyList<string> Pass { get; init; }

    [JsonPropertyName("pass_versions")]
    public required IReadOnlyList<string> PassVersions { get; init; }

    [JsonPropertyName("target_platforms")]
    public required IReadOnlyList<string> TargetPlatforms { get; init; }
}
