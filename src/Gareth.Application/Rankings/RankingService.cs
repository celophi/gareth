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
    public async Task<RankingPage> ListAsync(UserId userId, long masterEventId, int rankOffset, bool selfOnly)
    {
        var player = await GetAsync(userId);
        var board = RankingBoard.Of(await EntrantsAsync(masterEventId, player, player.RankingEntrantOf(masterEventId)));
        IReadOnlyList<RankingEntry> entries = selfOnly
            ? [.. board.EntryOf(player.UserId.Value) is { } own ? [own] : Array.Empty<RankingEntry>()]
            : board.Page(rankOffset);

        return new RankingPage(entries, player.RankingRecordOf(masterEventId));
    }

    public Task<RankingRecord> ReportAsync(UserId userId, long masterEventId, long targetUserId) =>
        playerChanges.ApplyAsync(userId, player => player.ReportRanking(masterEventId, targetUserId, masterDataProvider, timeProvider.GetUtcNow()));

    public async Task<RankingStanding?> StandingAfterAsync(UserId userId, RankingEntrant? own, RankingSubmission? submission)
    {
        if (submission is null)
        {
            return null;
        }

        var others = await OthersAsync(submission.MasterEventId, userId);
        var after = RankingBoard.Of(With(others, own));
        var before = submission.BestBefore is { } bestBefore ? RankingBoard.Of(With(others, own! with { Run = bestBefore })) : null;

        return new RankingStanding(
            submission.IsHighScoreUpdated,
            after.RankOf(userId.Value),
            before?.RankOf(userId.Value) ?? 0,
            after.EntryOf(userId.Value),
            after.Around(userId.Value));
    }

    public async Task<IReadOnlyList<GiftRecord>> PayRewardsAsync(UserId userId)
    {
        var now = timeProvider.GetUtcNow();
        var player = await GetAsync(userId);
        var due = player.RankingRewardsDue(masterDataProvider, now);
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

    public async Task<IReadOnlyList<RankingParty>> GetPartiesAsync(UserId userId, long masterQuestEpisodeId)
    {
        var player = await GetAsync(userId);
        return player.RankingPartiesWithPower(
            player.RankingPartiesOf(masterQuestEpisodeId, masterDataProvider), masterDataProvider);
    }

    public Task<IReadOnlyList<RankingParty>> SetPartiesAsync(UserId userId, IReadOnlyList<RankingParty> parties) =>
        playerChanges.ApplyAsync(userId, player => player.RankingPartiesWithPower(
            player.SetRankingParties(parties, masterDataProvider), masterDataProvider));

    public Task<RankingParty> RecommendPartyAsync(UserId userId, long masterQuestEpisodeId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            var party = player.RecommendRankingParty(masterQuestEpisodeId, partyId, attributeType, masterDataProvider);
            return player.RankingPartyWithPower(party, masterDataProvider);
        });

    private async Task<IReadOnlyList<RankingEntrant>> EntrantsAsync(long masterEventId, Player self, RankingEntrant? own) =>
        With(await OthersAsync(masterEventId, self.UserId), own);

    private async Task<IReadOnlyList<RankingEntrant>> OthersAsync(long masterEventId, UserId self) =>
        [.. (await playerRepository.ListRankingEntrantsAsync(masterEventId)).Where(other => other.UserId != self.Value)];

    private static IReadOnlyList<RankingEntrant> With(IReadOnlyList<RankingEntrant> others, RankingEntrant? own) =>
        own is null ? others : [.. others, own];

    private async Task<Player> GetAsync(UserId userId) =>
        await playerRepository.GetByNumberAsync(userId.AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);
}
