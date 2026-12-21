namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record MultiPartyDataModel
{
    public int PartyId { get; init; }

    public List<MultiPartySlotDataModel> Slots { get; init; } = [];

    public List<long> MasterItemIds { get; init; } = [];

    public long MasterUserTitleId { get; init; }

    public long MasterUserTitleIdForEfficacy { get; init; }

    public long Score { get; init; }
}
