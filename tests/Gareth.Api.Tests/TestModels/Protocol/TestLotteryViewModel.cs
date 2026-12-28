namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestLotteryViewModel
{
    public required long MasterLotteryId { get; init; }

    public required int DrawCount { get; init; }

    public required int DrawDailyCount { get; init; }

    public required long LastDrawAt { get; init; }

    public required long IssueRewardCount { get; init; }

    public required int Step { get; init; }

    public required int Point { get; init; }

    public required long RegisteredAt { get; init; }
}
