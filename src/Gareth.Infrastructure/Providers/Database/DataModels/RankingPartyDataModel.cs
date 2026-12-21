namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record RankingPartyDataModel
{
    public long MasterQuestEpisodeId { get; init; }

    public int PartyId { get; init; }

    public List<PartySlotDataModel> Slots { get; init; } = [];

    public List<long> MasterItemIds { get; init; } = [];

    public long MasterUserTitleId { get; init; }

    public long MasterUserTitleIdForEfficacy { get; init; }

    public bool IsSelected { get; init; }

    public long Score { get; init; }
}
