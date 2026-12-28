namespace Gareth.Api.Tests.TestModels.Rankings;

public sealed record TestRankingRequestViewModel
{
    public long? MasterEventId { get; set; }

    public int? RankOffset { get; set; }

    public bool? SelfOnly { get; set; }

    public long? TargetUserId { get; set; }

    public long? MasterQuestEpisodeId { get; set; }

    public int? PartyId { get; set; }

    public int? AttributeType { get; set; }

    public List<TestRankingPartyRequestViewModel?>? RankingParties { get; set; }

    public string? Hdr { get; set; }
}
