using System.ComponentModel.DataAnnotations;

namespace Gareth.Api.Coop;

public sealed record CoopOptions
{
    public const string Section = "Coop";

    [RegularExpression(
        "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}",
        ErrorMessage = "Set Coop:PhotonAppId to the App ID of a Photon PUN app, such as 00000000-1111-2222-3333-444444444444, or leave it empty to turn co-op off.")]
    public string? PhotonAppId { get; init; }

    public bool IsOn => !string.IsNullOrEmpty(PhotonAppId);
}
