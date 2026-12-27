namespace Gareth.Api.Ggl;

public sealed record GglMigrationCodeRequest(bool IsRenewal)
{
    private const string RenewQuery = "renew";
    private const string Renew = "1";

    public static ValueTask<GglMigrationCodeRequest?> BindAsync(HttpContext context) =>
        ValueTask.FromResult<GglMigrationCodeRequest?>(new(context.Request.Query[RenewQuery] == Renew));
}
