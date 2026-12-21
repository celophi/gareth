using Gareth.Api.Protocol;
using Gareth.Domain.Rankings;

namespace Gareth.Api.Rankings;

public sealed record EventReportStructViewModel(long MasterEventId, IReadOnlyList<long> ReportUserIds, GameTime LastReportedAt)
{
    public static EventReportStructViewModel From(RankingRecord record) =>
        new(record.MasterEventId, record.ReportedUserIds, GameTime.Of(record.LastReportedAt));
}
