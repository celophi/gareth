namespace Gareth.Api.Rankings;

public sealed record RankingPartyRecommendRequestViewModel(long? MasterQuestEpisodeId, int? PartyId, int? AttributeType, string? Hdr);
