using System.Text.Json.Serialization;

namespace Gareth.Api.Maintenance;

public sealed record MaintenanceViewModel(
    int Enabled,
    double Start,
    double End,
    string Region,
    IReadOnlyList<string> Cause,
    [property: JsonPropertyName("pass")] IReadOnlyList<string> Pass,
    [property: JsonPropertyName("pass_versions")] IReadOnlyList<string> PassVersions,
    [property: JsonPropertyName("target_platforms")] IReadOnlyList<string> TargetPlatforms);
