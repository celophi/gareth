namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestExchangeViewModel
{
    public required long MasterExchangeItemId { get; init; }

    public required int Count { get; init; }

    public required long CountedAt { get; init; }
}
