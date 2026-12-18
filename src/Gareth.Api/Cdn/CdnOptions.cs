using System.ComponentModel.DataAnnotations;

namespace Gareth.Api.Cdn;

public sealed record CdnOptions
{
    public const string Section = "Cdn";
    public const string DefaultDirectory = "data/server/cdn";
    public const string DefaultApkPackDirectory = "data/server/assetpacks";

    [Required(ErrorMessage = "Set Cdn:Directory to the folder with the asset bundles, or leave it out to use data/server/cdn.")]
    public string Directory { get; init; } = DefaultDirectory;

    [Required(ErrorMessage = "Set Cdn:ApkPackDirectory to the folder with the APK's asset packs, or leave it out to use data/server/assetpacks.")]
    public string ApkPackDirectory { get; init; } = DefaultApkPackDirectory;
}
