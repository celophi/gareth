using System.ComponentModel.DataAnnotations;

namespace Gareth.Infrastructure.Providers.MasterData;

public sealed record MasterDataOptions
{
    public const string Section = "MasterData";

    [Required(ErrorMessage = "Set MasterData:Directory to the folder with the master data tables, such as data/server/master.")]
    public string Directory { get; init; } = string.Empty;
}
