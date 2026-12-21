namespace Gareth.Api.Rankings;

public sealed record RankingListRequestViewModel(long? MasterEventId, int? RankOffset, bool? SelfOnly, string? Hdr);
