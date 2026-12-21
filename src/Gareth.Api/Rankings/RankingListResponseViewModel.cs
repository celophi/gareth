using Gareth.Api.Quests;

namespace Gareth.Api.Rankings;

public sealed record RankingListResponseViewModel(
    int Code, IReadOnlyList<RankingScoreStructViewModel> RankingScores, EventReportStructViewModel EventReport);
