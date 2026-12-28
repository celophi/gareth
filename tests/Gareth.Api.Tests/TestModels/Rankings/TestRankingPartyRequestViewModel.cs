using Gareth.Api.Tests.TestModels.Parties;

namespace Gareth.Api.Tests.TestModels.Rankings;

public sealed record TestRankingPartyRequestViewModel
{
    public long MasterQuestEpisodeId { get; set; }

    public int PartyId { get; set; }

    public List<TestPartySlotRequestViewModel?>? Slots { get; set; }

    public List<long>? MasterItemIds { get; set; }

    public long? MasterUserTitleId { get; set; }

    public long? MasterUserTitleIdForEfficacy { get; set; }

    public bool? IsSelected { get; set; }

    public long? Score { get; set; }
}
