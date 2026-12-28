namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestGiftDelivery
{
    public required int SentCount { get; init; }

    public required IReadOnlyList<long> MissedUserIds { get; init; }
}
