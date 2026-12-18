using System.ComponentModel.DataAnnotations;

namespace Gareth.Infrastructure.Providers.Signing;

public sealed record SigningOptions
{
    public const string Section = "Signing";

    [Required(ErrorMessage = "Set Signing:PrivateKeyPath to the PEM private key that keygen made.")]
    public string PrivateKeyPath { get; init; } = string.Empty;
}
