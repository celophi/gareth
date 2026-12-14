using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Cdn;

public record CdnOptions
{
    public const string Section = "Cdn";

    public string Directory { get; init; } = "build/cdn";

    public string ApkPackDirectory { get; init; } = "extracted/raw/assets/assetpack";
}
