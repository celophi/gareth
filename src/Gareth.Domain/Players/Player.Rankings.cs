using Gareth.Domain.Gifts;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Parties;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const long RankingRewardReasonId = GiftReasons.Ranking;

    public IReadOnlyList<RankingRecord> RankingRecords => _rankingLog.Records;

    public IReadOnlyList<RankingParty> StoredRankingParties => _partyBook.RankingParties;

    public RankingRecord RankingRecordOf(long masterEventId) => _rankingLog.RecordOf(masterEventId);

    public RankingEntrant? RankingEntrantOf(long masterEventId) =>
        _rankingLog.RecordOf(masterEventId).Best is { } run
            ? new RankingEntrant(UserId.Value, Profile.Name, Rank, Profile.FavoriteMasterCharacterId, RegisteredAt, run)
            : null;

    public IReadOnlyList<RankingParty> RankingParties(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        WithPower(
            [
                .. masterDataProvider.Events()
                    .Where(rankingEvent => rankingEvent.IsRanking && rankingEvent.Release.IsOpenAt(now, Region))
                    .SelectMany(_partyBook.RankingPartiesOf),
            ],
            masterDataProvider);

    public IReadOnlyList<RankingParty> RankingPartiesOf(long masterQuestEpisodeId, IMasterDataProvider masterDataProvider) =>
        WithPower(_partyBook.RankingPartiesOf(RankingEventOfEpisode(masterQuestEpisodeId, masterDataProvider)), masterDataProvider);

    public IReadOnlyList<RankingParty> SetRankingParties(IReadOnlyList<RankingParty> parties, IMasterDataProvider masterDataProvider) =>
        WithPower(
            _partyBook.SetRanking(parties, episodeId => masterDataProvider.EventOfEpisode(episodeId) is { IsRanking: true } found ? found : null),
            masterDataProvider);

    public RankingParty RecommendRankingParty(
        long masterQuestEpisodeId, int partyId, int attributeType, IMasterDataProvider masterDataProvider) =>
        WithPower(
            _partyBook.RecommendRanking(
                RankingEventOfEpisode(masterQuestEpisodeId, masterDataProvider), partyId, attributeType, AllCharacters(), masterDataProvider),
            PowerOf(masterDataProvider));

    public RankingRecord ReportRanking(long masterEventId, long targetUserId, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        _ = masterDataProvider.FindEvent(masterEventId) is { IsRanking: true }
            ? masterEventId
            : throw new GameException(GameErrorType.EventNotFound, $"Event {masterEventId} isn't a ranked event.");

        return _rankingLog.Report(masterEventId, targetUserId, now);
    }

    public IReadOnlyList<EventMasterInfo> RankingRewardsDue(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
        [.. masterDataProvider.Events().Where(rankingEvent => IsRankingRewardDue(rankingEvent, now))];

    public IReadOnlyList<GiftRecord> ClaimRankingReward(
        EventMasterInfo rankingEvent, int rank, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (!IsRankingRewardDue(rankingEvent, now))
        {
            return [];
        }

        _rankingLog.MarkRewarded(rankingEvent.MasterEventId);
        var reward = masterDataProvider.RankingRewardsOf(rankingEvent.MasterEventId).FirstOrDefault(row => row.Covers(rank));

        return reward is null
            ? []
            : [
                .. masterDataProvider.QuestRewardsOf(reward.MasterRewardGroupId)
                    .Select(row => _giftBox.Send(row.RewardType, row.RewardItemId, row.Quantity, RankingRewardReasonId, now)),
            ];
    }

    private bool IsRankingRewardDue(EventMasterInfo rankingEvent, DateTimeOffset now) =>
        rankingEvent.IsRanking
        && rankingEvent.ResultRelease.HasOpenedBy(now, Region)
        && _rankingLog.RecordOf(rankingEvent.MasterEventId) is { Best: not null, IsRewarded: false };

    private IReadOnlyList<QuestPartyMember> MembersFor(EventMasterInfo? rankingEvent) =>
        rankingEvent is null ? PartyCharacters() : _partyBook.RankingMembers(rankingEvent, AllCharacters());

    private RankingSubmission? SubmitRanking(
        EventMasterInfo? rankingEvent,
        QuestChapterMasterInfo chapter,
        QuestPlay play,
        IMasterDataProvider masterDataProvider,
        DateTimeOffset now)
    {
        if (rankingEvent is null || play.RankingScore is not { } score)
        {
            return null;
        }

        var party = _partyBook.SelectedRankingParty(rankingEvent).Slots;
        var run = new RankingRun(
            chapter.MasterQuestEpisodeId,
            chapter.MasterQuestChapterId,
            score.BoundedBy(masterDataProvider.FindRankingScore(chapter.MasterQuestChapterId)),
            play.ClearTime,
            [.. party.Select(slot => new RankingSlot(
                UnitOf(slot.MainCharacterId),
                GemUnitOf(slot.MainCharacterId, masterDataProvider),
                UnitOf(slot.SubCharacterId),
                GemUnitOf(slot.SubCharacterId, masterDataProvider)))],
            now);

        return _rankingLog.Submit(rankingEvent.MasterEventId, run);
    }

    private RankingUnit UnitOf(string characterId) =>
        AllCharacters().FirstOrDefault(character => characterId.Length > 0 && character.CharacterId == characterId) is { } character
            ? new RankingUnit(character.MasterCharacterId, character.Rarity, character.Level)
            : RankingUnit.None;

    private RankingUnit GemUnitOf(string characterId, IMasterDataProvider masterDataProvider) =>
        characterId.Length > 0 && _memoryGemCase.IdWornBy(characterId) is { Length: > 0 } memoryGemId
            ? GemUnit(_memoryGemCase.GemOf(memoryGemId), masterDataProvider)
            : RankingUnit.None;

    private static RankingUnit GemUnit(MemoryGemRecord gem, IMasterDataProvider masterDataProvider) =>
        new(gem.MasterMemoryGemId, masterDataProvider.FindMemoryGem(gem.MasterMemoryGemId)?.Rarity ?? 0, gem.Level);

    private static EventMasterInfo? RankingEventOf(long masterQuestEpisodeId, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.EventOfEpisode(masterQuestEpisodeId) is { IsRanking: true } rankingEvent ? rankingEvent : null;

    private static EventMasterInfo RankingEventOfEpisode(long masterQuestEpisodeId, IMasterDataProvider masterDataProvider) =>
        RankingEventOf(masterQuestEpisodeId, masterDataProvider)
            ?? throw new GameException(GameErrorType.PartyNotFound, $"Episode {masterQuestEpisodeId} has no ranking parties.");
}
