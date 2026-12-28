using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglMigrationCodeResponseViewModel
{
    public required string Result { get; init; }

    public required int Code { get; init; }

    public required string Message { get; init; }

    [JsonPropertyName("migration_code")]
    public required string MigrationCode { get; init; }
}
