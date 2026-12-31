using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Quests;

public class PlayerQuestBoostsTests
{
    private const long ChapterId = 210010001107;
    private const long OtherChapterId = 210010001106;
    private const long CookieId = 1100004;
    private const long IncenseId = 1100001;
    private const long CandyId = 1010001;
    private const int ChapterUserExp = 3;
    private const int ChapterUnitExp = 10;
    private const int ChapterLucre = 500;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    public PlayerQuestBoostsTests()
    {
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 1, 0, ChapterUserExp, ChapterUnitExp, ChapterLucre, 0, 0, 0, 0));
        _masterDataProviderMock.Setup(a => a.FindBoostItem(CookieId)).Returns(new BoostItemMasterInfo(CookieId, BoostType.AllyExp, 10_000));
        _masterDataProviderMock.Setup(a => a.FindBoostItem(IncenseId)).Returns(new BoostItemMasterInfo(IncenseId, BoostType.Lucre, 10_000));
        _masterDataProviderMock.Setup(a => a.GetCharacter(It.IsAny<long>())).Returns((long id) => new CharacterMasterInfo(id, 3, 1));
        _player.Items.Receive([new Balance(CookieId, 2), new Balance(IncenseId, 2), new Balance(CandyId, 2)]);
    }

    [Theory(DisplayName = "Player should consume selected boosts ")]
    [InlineData("once on clear", ChapterId, true, 1)]
    [InlineData("zero times on defeat", ChapterId, false, 2)]
    [InlineData("zero times for another chapter", OtherChapterId, true, 2)]
    public void Test1(string _, long chapter, bool cleared, int remaining)
    {
        Given("a battle with both boosts, a repeated cookie and an unrelated item ID");
        StartQuest(CookieId, CookieId, IncenseId, CandyId);

        When("the finish request also reports a cookie");
        var outcome = FinishQuest(chapter, cleared, new Balance(CookieId, 1));

        Then("I expect only the selected boosts to change on a matching clear");
        outcome.Granted.Items.Where(item => item.MasterId == CookieId || item.MasterId == IncenseId)
            .Should().BeEquivalentTo(remaining == 1 ? new Balance[] { new(CookieId, 1), new(IncenseId, 1) } : []);
        _player.Items.Of(CookieId).Quantity.Should().Be(remaining);
        _player.Items.Of(IncenseId).Quantity.Should().Be(remaining);
        _player.Items.Of(CandyId).Quantity.Should().Be(2);
    }

    [Fact(DisplayName = "Player should charge and pay for a boost only once when a clear is reported twice")]
    public void Test2()
    {
        Given("a quest cleared with one cookie selected");
        StartQuest(CookieId);
        FinishQuest(ChapterId, true);

        When("the same clear is reported again");
        var outcome = FinishQuest(ChapterId, true);

        Then("I expect one cookie to have been spent, and the normal EXP the second time");
        _player.Items.Of(CookieId).Quantity.Should().Be(1);
        outcome.UnitExp.Should().Be(ChapterUnitExp);
    }

    [Theory(DisplayName = "Player should earn double from a clear with ")]
    [InlineData("a Curious Cookie: ally EXP", new[] { CookieId }, 20, 500)]
    [InlineData("an Ample Incense: Lucre", new[] { IncenseId }, 10, 1000)]
    [InlineData("both: ally EXP and Lucre", new[] { CookieId, IncenseId }, 20, 1000)]
    [InlineData("the same boost listed twice: once", new[] { IncenseId, IncenseId }, 10, 1000)]
    [InlineData("no boost: nothing", new long[0], 10, 500)]
    public void Test3(string _, long[] boostIds, int unitExp, int lucre)
    {
        Given("a quest started with the boosts");
        StartQuest(boostIds);

        When("I clear it");
        var outcome = FinishQuest(ChapterId, true);

        Then("I expect the boosted amounts reported and paid, and the same rank EXP as always");
        (outcome.UnitExp, outcome.Lucre, outcome.UserExp).Should().Be((unitExp, lucre, ChapterUserExp));
        _player.Points.Of(Balances.LucrePointId).Quantity.Should().Be(lucre);
    }

    [Fact(DisplayName = "Player should earn the normal amounts with a boost they no longer own")]
    public void Test4()
    {
        Given("a quest started with an incense, and the last one gone before the clear");
        StartQuest(IncenseId);
        _player.Items.Use([new Balance(IncenseId, 2)]);

        When("I clear it");
        var outcome = FinishQuest(ChapterId, true);

        Then("I expect no extra Lucre");
        outcome.Lucre.Should().Be(ChapterLucre);
        _player.Items.Of(IncenseId).Quantity.Should().Be(0);
    }

    [Fact(DisplayName = "Player should earn nothing extra from boosts when the quest is lost")]
    public void Test5()
    {
        Given("a quest started with both boosts");
        StartQuest(CookieId, IncenseId);

        When("I lose it");
        var outcome = FinishQuest(ChapterId, false);

        Then("I expect no EXP and no Lucre");
        (outcome.UnitExp, outcome.Lucre).Should().Be((0, 0));
    }

    #region Helpers

    private void StartQuest(params long[] boostItemIds) =>
        _player.StartQuest(
            new QuestStart(ChapterId, [], false) { BoostItemIds = boostItemIds },
            _masterDataProviderMock.Object,
            Mock.Of<IRandomProvider>(),
            true,
            Defaults.UtcNow);

    private QuestFinishOutcome FinishQuest(long chapterId, bool isCleared, params Balance[] usedItems) =>
        _player.FinishQuest(
            new QuestPlay(chapterId, isCleared, 1000, [], usedItems, []),
            _masterDataProviderMock.Object,
            Mock.Of<IEquipmentLotteryService>(),
            Defaults.RegisteredAt);

    #endregion
}
