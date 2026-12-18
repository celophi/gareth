
namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record PartyDataModel
{
    public int PartyId { get; init; }

    public List<PartySlotDataModel> Slots { get; init; } = [];

    public List<long> MasterItemIds { get; init; } = [];

    public long MasterUserTitleId { get; init; }

    public long MasterUserTitleIdForEfficacy { get; init; }

    public long Score { get; init; }
}
