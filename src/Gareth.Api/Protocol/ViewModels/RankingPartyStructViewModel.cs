using Gareth.Domain.Parties;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RankingPartyStructViewModel(
    long MasterQuestEpisodeId,
    int PartyId,
    IReadOnlyList<PartySlotStructViewModel> Slots,
    IReadOnlyList<long> MasterItemIds,
    long MasterUserTitleId,
    long MasterUserTitleIdForEfficacy,
    bool IsSelected,
    long Score)
{
    public static RankingPartyStructViewModel From(RankingParty party) => new(
        party.MasterQuestEpisodeId,
        party.PartyId,
        [.. party.Slots.Select(slot => new PartySlotStructViewModel(slot.MainCharacterId, slot.SubCharacterId, slot.MainScore, slot.SubScore))],
        party.MasterItemIds,
        party.MasterUserTitleId,
        party.MasterUserTitleIdForEfficacy,
        party.IsSelected,
        party.Score);
}
