namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record RankingDataModel
{
    public long MasterEventId { get; init; }

    public RankingRunDataModel? Best { get; init; }

    public List<long> ReportedUserIds { get; init; } = [];

    public long? LastReportedAt { get; init; }

    public bool IsRewarded { get; init; }
}
