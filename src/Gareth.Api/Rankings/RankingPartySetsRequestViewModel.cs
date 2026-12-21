namespace Gareth.Api.Rankings;

public sealed record RankingPartySetsRequestViewModel(IReadOnlyList<RankingPartyRequestViewModel?>? RankingParties, string? Hdr);
