using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Quests;

public class PlayerQuestResumeTests
{
    private const long ChapterId = 210010000105;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    public PlayerQuestResumeTests()
    {
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 1, 0, 0, 0, 0, 0, 0, 0, 0));
    }

    [Fact(DisplayName = "Player should offer no battle to resume when none is in progress")]
    public void Test1()
    {
        When("I look for a battle to resume on a new player");
        var battle = _player.ResumableBattle;

        Then("I expect none");
        battle.Should().BeNull();
    }

    [Theory(DisplayName = "Player should offer the battle in progress to resume only when it kept its enemies, ")]
    [InlineData("so a battle with enemies can be resumed", 1, true)]
    [InlineData("so a battle that sent none cannot", 0, false)]
    public void Test2(string _, int enemyCount, bool canResume)
    {
        Given("a battle started with a Fire helper from Riesz and some enemies");
        _player.StartQuest(
            new QuestStart(ChapterId, [.. Enumerable.Range(1, enemyCount).Select(id => new QuestEnemy(id, 0))], false)
            {
                Helpers = [new QuestHelper(AccountNumber.From(2), 4)],
            },
            _masterDataProviderMock.Object,
            Mock.Of<IRandomProvider>(),
            false,
            Defaults.UtcNow);

        When("I look for a battle to resume");
        var battle = _player.ResumableBattle;

        Then("I expect it offered only when it kept its enemies, and Riesz's helper used either way");
        (battle is not null).Should().Be(canResume);
        _player.HelperUses.Single().Friend.Should().Be(AccountNumber.From(2));
    }

    [Theory(DisplayName = "Player should offer a ranked event battle to resume never, ")]
    [InlineData("because the game rebuilds a resumed battle with the normal party, not the ranked one", EventMasterInfo.RankingType, false)]
    [InlineData("while a battle of any other event can be resumed", 1, true)]
    public void Test3(string _, int eventType, bool canResume)
    {
        Given("a battle with an enemy started in an episode whose event is of the given type");
        _masterDataProviderMock
            .Setup(a => a.EventOfEpisode(1))
            .Returns(new EventMasterInfo(30001, 1, eventType, true, ReleaseWindow.Always, ReleaseWindow.Always));

        _player.StartQuest(
            new QuestStart(ChapterId, [new QuestEnemy(1, 0)], false),
            _masterDataProviderMock.Object,
            Mock.Of<IRandomProvider>(),
            false,
            Defaults.UtcNow);

        When("I look for a battle to resume");
        var battle = _player.ResumableBattle;

        Then("I expect a ranked battle never offered");
        (battle is not null).Should().Be(canResume);
    }
}
