namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestAccountBalanceChange
{
    public required int ExpectedAmount { get; init; }

    public required int Amount { get; init; }
}
