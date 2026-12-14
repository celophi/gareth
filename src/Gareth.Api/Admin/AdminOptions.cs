namespace Gareth.Api.Admin;

public record AdminOptions
{
    public const string Section = "Admin";

    public string? ApiKey { get; init; }
}
