using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Rankings;

public class PlayerRankingsAndTicketsTests
{
    private const long RankingEventId = 320000001001;
    private const long FullEventId = 320000002001;
    private const long ClosedEventId = 330000001001;
    private const long RankingEpisodeId = 200000032001;
    private const long FullEpisodeId = 200000032002;
    private const long ClosedEpisodeId = 200000033001;
    private const long LimitedEpisodeId = 200000031003;
    private const long RankingChapterId = 210032001101;
    private const long ClosedChapterId = 210033001101;
    private const long LimitedChapterId = 210031003101;
    private const long RewardGroupId = 420054100002;
    private const long TitleId = 15001032102;
    private const long WeaponId = 3201000051;

    private static readonly DateTimeOffset Now = Defaults.RegisteredAt;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IEquipmentLotteryService> _equipmentLotteryServiceMock = new();

    private readonly EventMasterInfo _rankingEvent =
        new(RankingEventId, RankingEpisodeId, EventMasterInfo.RankingType, false, ReleaseWindow.Always, ReleaseWindow.Always);

    private readonly EventMasterInfo _fullEvent =
        new(FullEventId, FullEpisodeId, EventMasterInfo.RankingType, true, ReleaseWindow.Always, ReleaseWindow.Always);

    private readonly EventMasterInfo _closedEvent = new(ClosedEventId, ClosedEpisodeId, 1, true, ReleaseWindow.Never, ReleaseWindow.Never);

    public PlayerRankingsAndTicketsTests()
    {
        _masterDataProviderMock.Setup(a => a.GetQuestChapter(It.IsAny<long>())).Returns((long chapterId) => chapterId switch
        {
            RankingChapterId => Chapter(RankingChapterId, RankingEpisodeId),
            ClosedChapterId => Chapter(ClosedChapterId, ClosedEpisodeId),
            _ => Chapter(chapterId, LimitedEpisodeId),
        });
        _masterDataProviderMock.Setup(a => a.Events()).Returns([_rankingEvent, _fullEvent, _closedEvent]);
        _masterDataProviderMock.Setup(a => a.FindEvent(RankingEventId)).Returns(_rankingEvent);
        _masterDataProviderMock.Setup(a => a.FindEvent(ClosedEventId)).Returns(_closedEvent);
        _masterDataProviderMock.Setup(a => a.EventOfEpisode(RankingEpisodeId)).Returns(_rankingEvent);
        _masterDataProviderMock.Setup(a => a.EventOfEpisode(FullEpisodeId)).Returns(_fullEvent);
        _masterDataProviderMock.Setup(a => a.EventOfEpisode(ClosedEpisodeId)).Returns(_closedEvent);
        _masterDataProviderMock.Setup(a => a.FindPlayLimit(LimitedEpisodeId))
            .Returns(new EpisodePlayLimitMasterInfo(LimitedEpisodeId, 3, PlayCountReset.Daily));
        _masterDataProviderMock.Setup(a => a.RankingRewardsOf(RankingEventId)).Returns(
        [
            new RankingRewardMasterInfo(340000100111, 1, 1, 420054100001),
            new RankingRewardMasterInfo(340000100112, 2, 3, RewardGroupId),
        ]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(RewardGroupId)).Returns(
        [
            new QuestRewardMasterInfo(415410000201, RewardGroupId, RewardType.Title, TitleId, 1),
            new QuestRewardMasterInfo(415410000202, RewardGroupId, RewardType.Weapon, WeaponId, 1),
            new QuestRewardMasterInfo(415410000203, RewardGroupId, RewardType.Gem, 0, 4800),
        ]);
    }

    [Fact(DisplayName = "Player should offer seven ranking parties for each open ranked event, the first selected with the avatar as its main")]
    public void Test1()
    {
        Given("a new player");
        var player = NewPlayer();

        When("I list the ranking parties");
        var parties = player.RankingParties(_masterDataProviderMock.Object, Now);

        Then("I expect seven parties for each of the two open ranked events, three slots each, and nothing stored yet");
        parties.Should().HaveCount(2 * PartyBook.MaxCount);
        parties.Where(party => party.IsSelected).Select(party => (party.MasterQuestEpisodeId, party.PartyId))
            .Should().Equal((RankingEpisodeId, 1), (FullEpisodeId, 1));
        parties.Should().OnlyContain(party => party.Slots.Count == PartyBook.SlotCount);
        parties[0].Slots[0].MainCharacterId.Should().Be(StarterRoster.AvatarCharacterId);
        player.StoredRankingParties.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should save a ranking party, move the selection to it and drop the subs of a half party")]
    public void Test2()
    {
        Given("a new player");
        var player = NewPlayer();

        When("I save party 3 as selected, with subs, for the half party event");
        var saved = player.SetRankingParties([Party(RankingEpisodeId, 3, "c00000001", "c00000002", isSelected: true)], _masterDataProviderMock.Object);

        Then("I expect all seven parties back, only party 3 selected, its sub dropped, and three slots");
        saved.Should().HaveCount(PartyBook.MaxCount);
        saved.Single(party => party.IsSelected).PartyId.Should().Be(3);
        saved[2].Slots.Should().HaveCount(PartyBook.SlotCount);
        saved[2].Slots[0].Should().Be(new PartySlot("c00000001", string.Empty, 0, 0));
        player.RankingPartiesOf(RankingEpisodeId, _masterDataProviderMock.Object).Single(party => party.IsSelected).PartyId.Should().Be(3);
    }

    [Fact(DisplayName = "Player should keep the subs of a full party and keep the selection when a saved party isn't selected")]
    public void Test3()
    {
        Given("a player whose second full party is selected");
        var player = NewPlayer();
        player.SetRankingParties([Party(FullEpisodeId, 2, "c00000001", "c00000002", isSelected: true)], _masterDataProviderMock.Object);

        When("I save party 4 without selecting it");
        var saved = player.SetRankingParties([Party(FullEpisodeId, 4, "c00000003", "c00000004", isSelected: false)], _masterDataProviderMock.Object);

        Then("I expect party 2 still selected and party 4's sub kept");
        saved.Single(party => party.IsSelected).PartyId.Should().Be(2);
        saved[3].Slots[0].SubCharacterId.Should().Be("c00000004");
    }

    [Theory(DisplayName = "Player should refuse to save ranking parties for an episode that is not ranked when ")]
    [InlineData("the episode has no event", LimitedEpisodeId)]
    [InlineData("the event is not ranked", ClosedEpisodeId)]
    public void Test4(string _, long episodeId)
    {
        Given("a new player");
        var player = NewPlayer();

        When("I save a party for that episode");
        var set = () => player.SetRankingParties([Party(episodeId, 1, "c00000001", "", isSelected: true)], _masterDataProviderMock.Object);

        Then("I expect a party error");
        set.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.PartyNotFound);
    }

    [Theory(DisplayName = "Player should refuse to read ranking parties for an episode that is not ranked when ")]
    [InlineData("the episode has no event", LimitedEpisodeId)]
    [InlineData("the event is not ranked", ClosedEpisodeId)]
    public void Test5(string _, long episodeId)
    {
        Given("a new player");
        var player = NewPlayer();

        When("I read the parties for that episode");
        var read = () => player.RankingPartiesOf(episodeId, _masterDataProviderMock.Object);

        Then("I expect a party error");
        read.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.PartyNotFound);
    }

    [Theory(DisplayName = "Player should record a ranked run with its party, even when the time ran out, when ")]
    [InlineData("the battle is won", true)]
    [InlineData("the time ran out", false)]
    public void Test6(string _, bool isCleared)
    {
        Given("a player whose ranking party has the avatar as its main");
        var player = NewPlayer();

        When("I finish a ranked chapter with a score");
        var outcome = FinishQuest(player, RankingChapterId, isCleared, RankingScore.None with { TotalScore = 23214, ClearBonusPoint = 2000 });

        Then("I expect a high score, the run kept with a party snapshot, and the ranking party's members sent back");
        outcome.Ranking!.IsHighScoreUpdated.Should().BeTrue();
        outcome.Ranking.MasterEventId.Should().Be(RankingEventId);
        var record = player.RankingRecordOf(RankingEventId);
        record.Best!.Score.TotalScore.Should().Be(23214);
        record.Best.Party.Should().HaveCount(PartyBook.SlotCount);
        record.Best.Party[0].MainCharacter.MasterId.Should().NotBe(0);
        record.Best.Party[0].SubCharacter.Should().Be(RankingUnit.None);
        outcome.PartyMembers.Should().HaveCount(PartyBook.SlotCount * 2);
        outcome.PartyMembers[0].CharacterId.Should().Be(StarterRoster.AvatarCharacterId);
        player.RankingEntrantOf(RankingEventId)!.UserId.Should().Be(player.UserId.Value);
        player.RankingRecords.Should().ContainSingle();
    }

    [Fact(DisplayName = "Player should not record a run for a ranked chapter finished without a score")]
    public void Test7()
    {
        Given("a new player");
        var player = NewPlayer();

        When("I finish a ranked chapter without a score");
        var unscored = FinishQuest(player, RankingChapterId, true, null);

        Then("I expect no run recorded");
        unscored.Ranking.Should().BeNull();
        player.RankingEntrantOf(RankingEventId).Should().BeNull();
    }

    [Fact(DisplayName = "Player should not record a run for a chapter outside ranked events")]
    public void Test8()
    {
        Given("a new player");
        var player = NewPlayer();

        When("I finish a limited chapter with a score");
        var unranked = FinishQuest(player, LimitedChapterId, true, RankingScore.None with { TotalScore = 500 });

        Then("I expect no run recorded");
        unranked.Ranking.Should().BeNull();
        player.RankingEntrantOf(RankingEventId).Should().BeNull();
    }

    [Fact(DisplayName = "Player should not use a try of a limited quest when the quest is lost, and still send the ticket back")]
    public void Test9()
    {
        Given("a new player");
        var player = NewPlayer();

        When("I lose the limited quest");
        var lost = FinishQuest(player, LimitedChapterId, false, null);

        Then("I expect the ticket untouched");
        lost.Tickets.Should().BeEquivalentTo([EpisodeTicket.Fresh(LimitedEpisodeId)]);
    }

    [Fact(DisplayName = "Player should use a try of a limited quest when the quest is won, and send the ticket back")]
    public void Test10()
    {
        Given("a player who lost the limited quest");
        var player = NewPlayer();
        FinishQuest(player, LimitedChapterId, false, null);

        When("I win it");
        var won = FinishQuest(player, LimitedChapterId, true, null);

        Then("I expect one try used after the win");
        won.Tickets.Should().BeEquivalentTo([new EpisodeTicket(LimitedEpisodeId, 1, Now)]);
        player.EpisodeTickets.Should().ContainSingle();
        player.TicketsFor(LimitedEpisodeId, _masterDataProviderMock.Object).Single().ConsumedCount.Should().Be(1);
    }

    [Fact(DisplayName = "Player should refuse to start a limited quest once the day's tries are used")]
    public void Test11()
    {
        Given("a player who won the limited quest three times today");
        var player = NewPlayer();
        for (var clear = 0; clear < 3; clear++)
        {
            FinishQuest(player, LimitedChapterId, true, null);
        }

        When("I start it again");
        var start = () => StartQuest(player, LimitedChapterId, isRetry: false);

        Then("I expect the start refused");
        start.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.EpisodeNoTriesLeft);
    }

    [Fact(DisplayName = "Player should let the game's retry of a limited quest through once the day's tries are used")]
    public void Test12()
    {
        Given("a player who won the limited quest three times today");
        var player = NewPlayer();
        for (var clear = 0; clear < 3; clear++)
        {
            FinishQuest(player, LimitedChapterId, true, null);
        }

        When("I retry it");
        var retry = () => StartQuest(player, LimitedChapterId, isRetry: true);

        Then("I expect the retry allowed");
        retry.Should().NotThrow();
    }

    [Fact(DisplayName = "Player should send the rank's rewards to the gift box, as ranking rewards")]
    public void Test13()
    {
        Given("a player with a ranked run");
        var player = NewPlayer();
        FinishQuest(player, RankingChapterId, true, RankingScore.None with { TotalScore = 100 });

        When("I claim the reward for rank 2");
        var gifts = player.ClaimRankingReward(_rankingEvent, 2, _masterDataProviderMock.Object, Now);

        Then("I expect the title, the weapon and the gems held, with the ranking reason, and the reward settled");
        gifts.Select(gift => (gift.RewardType, gift.ItemId, gift.ItemCount)).Should().Equal(
            (RewardType.Title, TitleId, 1),
            (RewardType.Weapon, WeaponId, 1),
            (RewardType.Gem, 0L, 4800));
        gifts.Should().OnlyContain(gift => gift.MasterReasonId == Player.RankingRewardReasonId);
        player.RankingRecordOf(RankingEventId).IsRewarded.Should().BeTrue();
    }

    [Fact(DisplayName = "Player should send the rank's rewards only once")]
    public void Test14()
    {
        Given("a player with a ranked run whose reward for rank 2 was claimed");
        var player = NewPlayer();
        FinishQuest(player, RankingChapterId, true, RankingScore.None with { TotalScore = 100 });
        player.ClaimRankingReward(_rankingEvent, 2, _masterDataProviderMock.Object, Now);

        When("I claim the reward for rank 2 again");
        var again = player.ClaimRankingReward(_rankingEvent, 2, _masterDataProviderMock.Object, Now);

        Then("I expect nothing the second time");
        again.Should().BeEmpty();
        player.RankingRecordOf(RankingEventId).IsRewarded.Should().BeTrue();
    }

    [Theory(DisplayName = "Player should send no ranking reward when ")]
    [InlineData("the player has no run", false, 2)]
    [InlineData("no reward covers the rank", true, 50)]
    public void Test15(string _, bool hasRun, int rank)
    {
        Given("a player, with or without a ranked run");
        var player = NewPlayer();
        if (hasRun)
        {
            FinishQuest(player, RankingChapterId, true, RankingScore.None with { TotalScore = 100 });
        }

        When("I claim the reward for the rank");
        var gifts = player.ClaimRankingReward(_rankingEvent, rank, _masterDataProviderMock.Object, Now);

        Then("I expect no gifts, and the reward settled only when there was a run");
        gifts.Should().BeEmpty();
        player.RankingRecordOf(RankingEventId).IsRewarded.Should().Be(hasRun);
    }

    [Fact(DisplayName = "Player should take a title from the gift box into the profile")]
    public void Test16()
    {
        Given("a player whose rank reward is in the gift box");
        var player = NewPlayer();
        FinishQuest(player, RankingChapterId, true, RankingScore.None with { TotalScore = 100 });
        var gifts = player.ClaimRankingReward(_rankingEvent, 2, _masterDataProviderMock.Object, Now);

        When("I receive the title twice over");
        player.ReceiveGifts([gifts[0].GiftId], _masterDataProviderMock.Object, Now);

        Then("I expect the title once in the profile");
        player.Profile.TitleIds.Should().Equal(TitleId);
    }

    [Theory(DisplayName = "Player should refuse a report when ")]
    [InlineData("the event is not ranked", ClosedEventId)]
    [InlineData("the event does not exist", 1L)]
    public void Test17(string _, long eventId)
    {
        Given("a new player");
        var player = NewPlayer();

        When("I report another player in that event");
        var report = () => player.ReportRanking(eventId, 1000001, _masterDataProviderMock.Object, Now);

        Then("I expect no such ranked event");
        report.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.EventNotFound);
    }

    [Fact(DisplayName = "Player should owe a ranking reward only for a ranked event with a run whose results are out")]
    public void Test18()
    {
        Given("a player with a ranked run");
        var player = NewPlayer();
        FinishQuest(player, RankingChapterId, true, RankingScore.None with { TotalScore = 100 });

        When("I ask which rewards are due");
        var due = player.RankingRewardsDue(_masterDataProviderMock.Object, Now);

        Then("I expect only the ranked event with the run");
        due.Should().Equal(_rankingEvent);
    }

    [Fact(DisplayName = "Player should send no ranking reward before the event's results are out")]
    public void Test19()
    {
        Given("a player with a ranked run, and the same event before its results are out");
        var player = NewPlayer();
        FinishQuest(player, RankingChapterId, true, RankingScore.None with { TotalScore = 100 });
        var unreleased = _rankingEvent with { ResultRelease = ReleaseWindow.Never };

        When("I claim the unreleased one");
        var early = player.ClaimRankingReward(unreleased, 2, _masterDataProviderMock.Object, Now);

        Then("I expect nothing claimed before the results");
        early.Should().BeEmpty();
        player.RankingRecordOf(RankingEventId).IsRewarded.Should().BeFalse();
    }

    #region Helpers

    private static Player NewPlayer() =>
        TestPlayers.With();

    private static RankingParty Party(long episodeId, int partyId, string mainCharacterId, string subCharacterId, bool isSelected) =>
        new(episodeId, partyId, [new PartySlot(mainCharacterId, subCharacterId, 0, 0)], [], 0, 0, isSelected, 0);

    private static QuestChapterMasterInfo Chapter(long chapterId, long episodeId) =>
        new(chapterId, episodeId, 0, 0, 0, 0, 0, 0, 0, 0);

    private QuestFinishOutcome FinishQuest(Player player, long chapterId, bool isCleared, RankingScore? score) =>
        player.FinishQuest(
            new QuestPlay(chapterId, isCleared, 30, [], [], []) { RankingScore = score },
            _masterDataProviderMock.Object,
            _equipmentLotteryServiceMock.Object,
            Now);

    private void StartQuest(Player player, long chapterId, bool isRetry) =>
        player.StartQuest(new QuestStart(chapterId, [], isRetry), _masterDataProviderMock.Object, Mock.Of<IRandomProvider>(), false, Now);

    #endregion
}
