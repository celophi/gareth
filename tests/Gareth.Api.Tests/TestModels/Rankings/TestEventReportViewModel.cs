namespace Gareth.Api.Tests.TestModels.Rankings;

public sealed record TestEventReportViewModel
{
    public required long MasterEventId { get; init; }

    public required IReadOnlyList<long> ReportUserIds { get; init; }

    public required long LastReportedAt { get; init; }
}
