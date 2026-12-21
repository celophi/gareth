using Gareth.Api.Parties;
using Gareth.Domain.Parties;

namespace Gareth.Api.Rankings;

public sealed record RankingPartyRequestViewModel(
    long MasterQuestEpisodeId,
    int PartyId,
    IReadOnlyList<PartySlotRequestViewModel?>? Slots,
    IReadOnlyList<long>? MasterItemIds,
    long? MasterUserTitleId,
    long? MasterUserTitleIdForEfficacy,
    bool? IsSelected,
    long? Score)
{
    public RankingParty ToRankingParty() => new(
        MasterQuestEpisodeId,
        PartyId,
        [.. (Slots ?? []).Select(PartySlotRequestViewModel.ToPartySlot)],
        MasterItemIds ?? [],
        MasterUserTitleId ?? 0,
        MasterUserTitleIdForEfficacy ?? 0,
        IsSelected ?? false,
        Score ?? 0);
}
