using Gareth.Domain.Rankings;

namespace Gareth.Application.Rankings;

public sealed record RankingPage(IReadOnlyList<RankingEntry> Entries, RankingRecord Record);
