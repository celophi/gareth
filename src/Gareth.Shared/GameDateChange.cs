namespace Gareth.Shared;

public sealed record GameDateChange(string? GameDate)
{
    public const string Today = "today";

    public const string DateFormat = "yyyy-MM-dd";
}
