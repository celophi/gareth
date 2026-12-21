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
        [
            .. (Slots ?? []).Select(slot => new PartySlot(
                slot?.MainCharacterId ?? string.Empty,
                slot?.SubCharacterId ?? string.Empty,
                slot?.MainScore ?? 0,
                slot?.SubScore ?? 0)),
        ],
        MasterItemIds ?? [],
        MasterUserTitleId ?? 0,
        MasterUserTitleIdForEfficacy ?? 0,
        IsSelected ?? false,
        Score ?? 0);
}
