namespace Gareth.Api.Ggl;

public sealed record GglMigrationCodeResponseViewModel(string MigrationCode)
{
    public string Result { get; init; } = "OK";

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;

    public string MigrationCode { get; init; } = MigrationCode;
}
