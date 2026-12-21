namespace Gareth.Domain.Parties;

public sealed record RankingParty(
    long MasterQuestEpisodeId,
    int PartyId,
    IReadOnlyList<PartySlot> Slots,
    IReadOnlyList<long> MasterItemIds,
    long MasterUserTitleId,
    long MasterUserTitleIdForEfficacy,
    bool IsSelected,
    long Score);
