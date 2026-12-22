namespace Gareth.Api.Admin;

public sealed record AdminOptions
{
    public const string Section = "Admin";

    public string? ApiKey { get; init; }

    public int? Port { get; init; }
}
