using System.ComponentModel.DataAnnotations;

namespace Gareth.Api.Maintenance;

public sealed record MaintenanceOptions
{
    public const string Section = "Maintenance";

    public int Enabled { get; init; }

    public bool IsOn => Enabled > 0;

    public double Start { get; init; }

    public double End { get; init; }

    [Required(ErrorMessage = "Set Maintenance:Region, such as ALL.")]
    public string Region { get; init; } = string.Empty;
}
