using System.Text.Json;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

public sealed record MasterDataOptions
{
    public const string Section = "MasterData";
    public const string DefaultDirectory = "data/server/master";

    public string Directory { get; init; } = DefaultDirectory;
}
