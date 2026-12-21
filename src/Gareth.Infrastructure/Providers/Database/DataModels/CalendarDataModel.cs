namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record CalendarDataModel
{
    public string Id { get; init; } = string.Empty;

    public int ShiftWeeks { get; init; }

    public List<int> EarlierShiftWeeks { get; init; } = [];
}
