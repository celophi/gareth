using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Cdn;

public sealed record CdnOptions
{
    public const string Section = "Cdn";
    public const string DefaultDirectory = "data/server/cdn";
    public const string DefaultApkPackDirectory = "data/server/assetpacks";

    public string Directory { get; init; } = DefaultDirectory;

    public string ApkPackDirectory { get; init; } = DefaultApkPackDirectory;
}
