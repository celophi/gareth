namespace Gareth.Api.Limits;

public sealed record LimitsOptions
{
    public const string Section = "Limits";

    public int NewAccountsPerHour { get; init; }

    public int RequestsPerMinute { get; init; }
}
