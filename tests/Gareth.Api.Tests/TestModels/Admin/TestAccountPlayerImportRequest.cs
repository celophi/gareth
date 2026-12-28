namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestAccountPlayerImportRequest
{
    public required TestPlayerTransferPackage? Package { get; init; }

    public required long ExpectedTargetVersion { get; init; }
}
