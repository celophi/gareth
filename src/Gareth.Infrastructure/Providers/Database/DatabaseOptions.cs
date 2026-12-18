using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Gareth.Infrastructure.Providers.Database;

public sealed record DatabaseOptions
{
    public const string Section = "ConnectionStrings";

    [Required(ErrorMessage = "Set ConnectionStrings:Gareth to the MongoDB URL, such as mongodb://localhost:27017/gareth.")]
    [ConfigurationKeyName("Gareth")]
    public string ConnectionString { get; init; } = string.Empty;
}
