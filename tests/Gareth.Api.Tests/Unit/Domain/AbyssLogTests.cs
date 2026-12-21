using Gareth.Domain.Abysses;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class AbyssLogTests
{
    private const long AbyssId = 900100000002;
    private const long EpisodeId = 200000041010;
    private const long Floor2Id = 210041010102;
    private const long Floor4Id = 210041010104;
    private const long Floor10Id = 210041010110;
    private const long Floor12Id = 210041010112;
    private const long Floor100Id = 210041010200;

    private static readonly DateTimeOffset Now = Defaults.RegisteredAt;
    private static readonly GameRegion Region = GameRegion.Americas;

    private static readonly AbyssMasterInfo Abyss = new(AbyssId, EpisodeId, 100, 10, 2, 5, 2, ReleaseWindow.Always);

    private readonly AbyssLog _log = AbyssLog.Empty;

    [Fact(DisplayName = "Abyss log should start a run on the first floor, at the first stage, with one try used when the player has never entered")]
    public void Test1()
    {
        When("I start the abyss");
        var record = _log.Start(Abyss, Now, Region);

        Then("I expect a run with no cursor, at the first stage, with one of the two tries used");
        record.Should().BeEquivalentTo(new
        {
            MasterAbyssId = AbyssId,
            IsChallenging = true,
            IsSectionStarted = true,
            ClearedSectionQuestNumber = 0,
            QuestStage = 1,
            CursorMasterQuestChapterId = 0L,
            CheckpointMasterQuestChapterId = 0L,
            ChallengeCount = 1,
            StartedAt = (DateTimeOffset?)Now,
            LastChallengedAt = (DateTimeOffset?)Now,
        });
        record.RemainingChallengeCount(Abyss).Should().Be(1);
    }

    [Fact(DisplayName = "Abyss log should start the next section without using a try when a run is already going")]
    public void Test2()
    {
        Given("a run that reached the floor 10 checkpoint");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor10Id, 10), Cleared(), [], Now, Region);

        When("I start again, as the game does for the next tier");
        var record = _log.Start(Abyss, Now, Region);

        Then("I expect the section started and still one try used");
        record.IsSectionStarted.Should().BeTrue();
        record.ChallengeCount.Should().Be(1);
    }

    [Fact(DisplayName = "Abyss log should refuse a start when no tries are left")]
    public void Test3()
    {
        Given("two runs that ended in a failure");
        for (var run = 0; run < 2; run++)
        {
            _log.Start(Abyss, Now, Region);
            _log.Finish(Abyss, Chapter(Floor2Id, 2), Failed(), [], Now, Region);
        }

        When("I start a third time");
        var start = () => _log.Start(Abyss, Now, Region);

        Then("I expect no tries left");
        start.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.AbyssNoChallengeLeft);
    }

    [Fact(DisplayName = "Abyss log should give the tries back on the next game day")]
    public void Test4()
    {
        Given("both tries used today");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor2Id, 2), Failed(), [], Now, Region);
        _log.Start(Abyss, Now, Region);

        When("I read the record a day later");
        var record = _log.RecordOf(Abyss, Now.AddDays(1), Region);

        Then("I expect both tries back, with the run kept");
        record.RemainingChallengeCount(Abyss).Should().Be(2);
        record.IsChallenging.Should().BeTrue();
    }

    [Fact(DisplayName = "Abyss log should add a bought try and count it against the daily limit")]
    public void Test5()
    {
        Given("both tries used");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor2Id, 2), Failed(), [], Now, Region);
        _log.Start(Abyss, Now, Region);

        When("I buy one try");
        var record = _log.Recover(Abyss, 1, Now, Region);

        Then("I expect one try left, and one bought today");
        record.RemainingChallengeCount(Abyss).Should().Be(1);
        record.DailyRecoveryChallengeCount.Should().Be(1);
        record.LastRecoveredAt.Should().Be(Now);
    }

    [Theory(DisplayName = "Abyss log should refuse to sell tries when ")]
    [InlineData("the quantity is zero", 0, 0)]
    [InlineData("the daily limit is already reached", 5, 1)]
    [InlineData("the quantity would pass the daily limit", 3, 3)]
    public void Test6(string _, int alreadyBought, int quantity)
    {
        Given("tries already bought today");
        if (alreadyBought > 0)
        {
            _log.Recover(Abyss, alreadyBought, Now, Region);
        }

        When("I buy more");
        var recover = () => _log.Recover(Abyss, quantity, Now, Region);

        Then("I expect the limit error");
        recover.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.AbyssRecoveryLimit);
    }

    [Fact(DisplayName = "Abyss log should move the cursor to the cleared floor and count each ally's use when a floor is cleared")]
    public void Test7()
    {
        Given("a run where the first floor was cleared by two allies");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor2Id, 2), Cleared(), [Member("c1", 600210204001), Member("c2", 600210311001)], Now, Region);

        When("I clear the next floor with the first ally and a new one");
        var record = _log.Finish(Abyss, Chapter(Floor4Id, 4), Cleared(), [Member("c1", 600210204001), Member("c3", 600210205001)], Now, Region);

        Then("I expect the cursor on that floor, back at the first stage, and the uses counted");
        record.CursorMasterQuestChapterId.Should().Be(Floor4Id);
        record.MaxMasterQuestChapterId.Should().Be(Floor4Id);
        record.QuestStage.Should().Be(1);
        record.IsChallenging.Should().BeTrue();
        record.ClearedSectionQuestNumber.Should().Be(0);
        record.Characters.Should().BeEquivalentTo(new[]
        {
            new AbyssCharacterUse("c1", 600210204001, 2),
            new AbyssCharacterUse("c3", 600210205001, 1),
            new AbyssCharacterUse("c2", 600210311001, 1),
        });
    }

    [Fact(DisplayName = "Abyss log should end the try, keep the cursor and carry the boss damage and stage when a floor is failed")]
    public void Test8()
    {
        Given("a run where the first floor was cleared and a boss was hurt once before");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor2Id, 2), Cleared(), [], Now, Region);
        _log.Finish(Abyss, Chapter(Floor4Id, 4), Failed(bossDamage: 300, questStage: 2), [], Now, Region);

        When("I fail the floor again");
        var record = _log.Finish(Abyss, Chapter(Floor4Id, 4), Failed(bossDamage: 200, questStage: 3), [], Now, Region);

        Then("I expect the try over, the cursor kept, the damage added up and the stage reached");
        record.IsChallenging.Should().BeFalse();
        record.CursorMasterQuestChapterId.Should().Be(Floor2Id);
        record.BossDamage.Should().Be(500);
        record.QuestStage.Should().Be(3);
    }

    [Fact(DisplayName = "Abyss log should keep the stage when a failed floor reports no stage")]
    public void Test9()
    {
        Given("a run that failed at the second stage");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor2Id, 2), Failed(questStage: 2), [], Now, Region);

        When("I fail again without a stage");
        var record = _log.Finish(Abyss, Chapter(Floor2Id, 2), Failed(), [], Now, Region);

        Then("I expect the second stage kept");
        record.QuestStage.Should().Be(2);
    }

    [Fact(DisplayName = "Abyss log should set a checkpoint, count the section and free the allies when the last floor of a section is cleared")]
    public void Test10()
    {
        Given("a run with an ally used and a hurt boss");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor10Id, 10), Failed(bossDamage: 100, questStage: 3), [Member("c1", 600210204001)], Now, Region);
        _log.Start(Abyss, Now, Region);

        When("I clear floor 10");
        var record = _log.Finish(Abyss, Chapter(Floor10Id, 10), Cleared(), [Member("c1", 600210204001)], Now, Region);

        Then("I expect the checkpoint there, the next section waiting to start, and the allies and damage reset");
        record.Should().BeEquivalentTo(new
        {
            IsChallenging = true,
            IsSectionStarted = false,
            ClearedSectionQuestNumber = 1,
            BossDamage = 0,
            QuestStage = 1,
            CursorMasterQuestChapterId = Floor10Id,
            CheckpointMasterQuestChapterId = Floor10Id,
            MaxMasterQuestChapterId = Floor10Id,
            Characters = Array.Empty<AbyssCharacterUse>(),
        });
    }

    [Fact(DisplayName = "Abyss log should end the run when the top floor is cleared")]
    public void Test11()
    {
        Given("a run");
        _log.Start(Abyss, Now, Region);

        When("I clear floor 100");
        var record = _log.Finish(Abyss, Chapter(Floor100Id, 100), Cleared(), [], Now, Region);

        Then("I expect the run over at the last checkpoint");
        record.IsChallenging.Should().BeFalse();
        record.CheckpointMasterQuestChapterId.Should().Be(Floor100Id);
        record.ClearedSectionQuestNumber.Should().Be(1);
    }

    [Fact(DisplayName = "Abyss log should go back to the last checkpoint and keep the cleared sections when the player retreats")]
    public void Test12()
    {
        Given("a run past the first checkpoint, with a floor of the next section cleared");
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor10Id, 10), Cleared(), [], Now, Region);
        _log.Start(Abyss, Now, Region);
        _log.Finish(Abyss, Chapter(Floor12Id, 12), Cleared(), [Member("c1", 600210204001)], Now, Region);

        When("I retreat");
        var record = _log.GiveUp(Abyss, Now, Region);

        Then("I expect the run over at floor 10, with its section still cleared and the allies freed");
        record.Should().BeEquivalentTo(new
        {
            IsChallenging = false,
            IsSectionStarted = false,
            ClearedSectionQuestNumber = 1,
            CursorMasterQuestChapterId = Floor10Id,
            MaxMasterQuestChapterId = Floor12Id,
            Characters = Array.Empty<AbyssCharacterUse>(),
        });
    }

    [Fact(DisplayName = "Abyss log should list the stored records when a player has entered an abyss")]
    public void Test13()
    {
        Given("a started abyss");
        _log.Start(Abyss, Now, Region);

        When("I list the records");
        var records = _log.Records;

        Then("I expect the one record");
        records.Should().ContainSingle().Which.MasterAbyssId.Should().Be(AbyssId);
    }

    #region Helpers

    private static QuestChapterMasterInfo Chapter(long chapterId, int floor) =>
        new(chapterId, EpisodeId, 0, 1, 1, 100, 0, 0, 0, 0) { ChapterNum = floor };

    private static QuestPlay Cleared() => new(0, true, 30, [], [], []);

    private static QuestPlay Failed(int bossDamage = 0, int questStage = 0) =>
        new(0, false, 60, [], [], [], BossDamage: bossDamage, QuestStage: questStage);

    private static QuestPartyMember Member(string characterId, long masterCharacterId) => new(characterId, masterCharacterId, 0, 5, 100);

    #endregion
}
