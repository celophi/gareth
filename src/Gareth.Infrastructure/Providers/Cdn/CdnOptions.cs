using System.ComponentModel.DataAnnotations;

namespace Gareth.Infrastructure.Providers.Cdn;

public sealed record CdnOptions
{
    public const string Section = "Cdn";

    [Required(ErrorMessage = "Set Cdn:Directory to the folder with the asset bundles, such as data/server/cdn.")]
    public string Directory { get; init; } = string.Empty;

    [Required(ErrorMessage = "Set Cdn:ApkPackDirectory to the folder with the APK's asset packs, such as data/server/assetpacks.")]
    public string ApkPackDirectory { get; init; } = string.Empty;
}
