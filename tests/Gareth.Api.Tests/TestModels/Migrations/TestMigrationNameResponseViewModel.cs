namespace Gareth.Api.Tests.TestModels.Migrations;

public sealed record TestMigrationNameResponseViewModel
{
    public required int Code { get; init; }

    public required string Name { get; init; }

    public required long UserId { get; init; }
}
