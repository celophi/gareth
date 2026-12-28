namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestRankingPartyViewModel
{
    public required long MasterQuestEpisodeId { get; init; }

    public required int PartyId { get; init; }

    public required IReadOnlyList<TestPartySlotViewModel> Slots { get; init; }

    public required IReadOnlyList<long> MasterItemIds { get; init; }

    public required long MasterUserTitleId { get; init; }

    public required long MasterUserTitleIdForEfficacy { get; init; }

    public required bool IsSelected { get; init; }

    public required long Score { get; init; }
}
