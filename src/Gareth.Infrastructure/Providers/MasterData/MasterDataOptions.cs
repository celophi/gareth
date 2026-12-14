using System.Text.Json;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

public record MasterDataOptions
{
    public const string Section = "MasterData";

    public string Directory { get; init; } = "build/master";
}
