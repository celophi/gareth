namespace Gareth.Api.Maintenance;

public sealed record MaintenanceOptions
{
    public const string Section = "Maintenance";

    public int Enabled { get; init; }

    public double Start { get; init; }

    public double End { get; init; }

    public string Region { get; init; } = "ALL";
}
