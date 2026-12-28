namespace Gareth.Api.Tests.TestModels.Rankings;

public sealed record TestEventReportResponseViewModel
{
    public required int Code { get; init; }

    public required TestEventReportViewModel EventReport { get; init; }
}
