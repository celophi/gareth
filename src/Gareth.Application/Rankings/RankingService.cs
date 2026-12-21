using Gareth.Application.Players;
using Gareth.Domain.Gifts;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Rankings;

internal class RankingService(
    IPlayerChanges playerChanges,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IRankingService
{
    public async Task<RankingPage> ListAsync(string? userId, long masterEventId, int rankOffset, bool selfOnly)
    {
        var player = await GetAsync(userId);
        var board = RankingBoard.Of(await EntrantsAsync(masterEventId, player, player.RankingEntrantOf(masterEventId)));
        IReadOnlyList<RankingEntry> entries = selfOnly
            ? [.. board.EntryOf(player.UserId.Value) is { } own ? [own] : Array.Empty<RankingEntry>()]
            : board.Page(rankOffset);

        return new RankingPage(entries, player.RankingRecordOf(masterEventId));
    }

    public Task<RankingRecord> ReportAsync(string? userId, long masterEventId, long targetUserId) =>
        playerChanges.ApplyAsync(userId, player => player.ReportRanking(masterEventId, targetUserId, masterDataProvider, timeProvider.GetUtcNow()));

    public async Task<RankingStanding?> StandingAfterAsync(Player player, RankingSubmission? submission)
    {
        if (submission is null)
        {
            return null;
        }

        var after = RankingBoard.Of(await EntrantsAsync(submission.MasterEventId, player, player.RankingEntrantOf(submission.MasterEventId)));
        var before = submission.BestBefore is { } bestBefore
            ? RankingBoard.Of(await EntrantsAsync(
                submission.MasterEventId,
                player,
                player.RankingEntrantOf(submission.MasterEventId)! with { Run = bestBefore }))
            : null;
        var userId = player.UserId.Value;

        return new RankingStanding(
            submission.IsHighScoreUpdated,
            after.RankOf(userId),
            before?.RankOf(userId) ?? 0,
            after.EntryOf(userId),
            after.Around(userId));
    }

    public async Task<IReadOnlyList<GiftRecord>> PayRewardsAsync(string? userId)
    {
        var now = timeProvider.GetUtcNow();
        var player = await GetAsync(userId);
        var due = masterDataProvider.Events()
            .Where(rankingEvent => rankingEvent.IsRanking && rankingEvent.ResultRelease.HasOpenedBy(now, player.Region))
            .Where(rankingEvent => player.RankingRecordOf(rankingEvent.MasterEventId) is { Best: not null, IsRewarded: false })
            .ToList();
        if (due.Count == 0)
        {
            return [];
        }

        List<(EventMasterInfo Event, int Rank)> ranks = [];
        foreach (var rankingEvent in due)
        {
            var board = RankingBoard.Of(await EntrantsAsync(
                rankingEvent.MasterEventId, player, player.RankingEntrantOf(rankingEvent.MasterEventId)));
            ranks.Add((rankingEvent, board.RankOf(player.UserId.Value)));
        }

        return await playerChanges.ApplyAsync(
            userId,
            changing => (IReadOnlyList<GiftRecord>)[
                .. ranks.SelectMany(pair => changing.ClaimRankingReward(pair.Event, pair.Rank, masterDataProvider, now)),
            ]);
    }

    public async Task<IReadOnlyList<RankingParty>> GetPartiesAsync(string? userId, long masterQuestEpisodeId) =>
        (await GetAsync(userId)).RankingPartiesOf(masterQuestEpisodeId, masterDataProvider);

    public Task<IReadOnlyList<RankingParty>> SetPartiesAsync(string? userId, IReadOnlyList<RankingParty> parties) =>
        playerChanges.ApplyAsync(userId, player => player.SetRankingParties(parties, masterDataProvider));

    public Task<RankingParty> RecommendPartyAsync(string? userId, long masterQuestEpisodeId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player => player.RecommendRankingParty(masterQuestEpisodeId, partyId, attributeType, masterDataProvider));

    private async Task<IReadOnlyList<RankingEntrant>> EntrantsAsync(long masterEventId, Player self, RankingEntrant? own) =>
        [
            .. (await playerRepository.ListAsync())
                .Where(other => other.Number != self.Number)
                .Select(other => other.RankingEntrantOf(masterEventId))
                .OfType<RankingEntrant>(),
            .. own is null ? [] : new[] { own },
        ];

    private async Task<Player> GetAsync(string? userId) =>
        await playerRepository.GetByNumberAsync(UserId.Parse(userId).AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);
}
