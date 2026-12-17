
namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record PartySlotDataModel
{
    public string MainCharacterId { get; init; } = string.Empty;

    public string SubCharacterId { get; init; } = string.Empty;

    public long MainScore { get; init; }

    public long SubScore { get; init; }
}
