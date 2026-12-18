using System.ComponentModel.DataAnnotations;

namespace Gareth.Infrastructure.Providers.MasterData;

public sealed record MasterDataOptions
{
    public const string Section = "MasterData";
    public const string DefaultDirectory = "data/server/master";

    [Required(ErrorMessage = "Set MasterData:Directory to the folder with the master data tables, or leave it out to use data/server/master.")]
    public string Directory { get; init; } = DefaultDirectory;
}
