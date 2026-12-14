using Gareth.Domain.Identity;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class LotteryRulesTests
{
    private const long PaidLotteryId = 6002000201;
    private const long RateGroupId = 2;
    private const long RewardGroupId = 7;
    private const long NewCharacterId = 600210301002;
    private const long OwnedCharacterId = 600210305001;
    private const long WeaponId = 3201000021;

    private readonly Mock<IPlayerRepository> _playerRepositoryMock = new();
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new();
    private readonly Mock<IRandomProvider> _randomProviderMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

    public LotteryRulesTests()
    {
        _playerRepositoryMock.Setup(a => a.GetByNumberAsync(It.IsAny<AccountNumber>())).ReturnsAsync(() => _player);
        _randomProviderMock.Setup(a => a.NextInt(It.IsAny<int>())).Returns(0);
        _timeProviderMock.Setup(a => a.GetUtcNow()).Returns(Defaults.UtcNow);
        _masterDataProviderMock.Setup(a => a.RateGroupsOf(RateGroupId)).Returns([new LotteryRateGroup(RewardGroupId, 100)]);
        _masterDataProviderMock.Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns<long>(id => new CharacterMasterInfo(id, 3, WeaponId));
        GivenLottery(PaidLotteryId, rewardCount: 1, limitDrawCount: 0);
        GivenRewards(NewCharacterId);
    }

    private void GivenLottery(long masterLotteryId, int rewardCount, int limitDrawCount) =>
        _masterDataProviderMock.Setup(a => a.FindLottery(masterLotteryId))
            .Returns(new LotteryMasterInfo(masterLotteryId, 6001000001, RateGroupId, rewardCount, 0, 0, limitDrawCount));

    private void GivenRewards(params long[] masterCharacterIds) =>
        _masterDataProviderMock.Setup(a => a.RewardsOf(RewardGroupId))
            .Returns([.. masterCharacterIds.Select((id, index) =>
                new LotteryRewardMasterInfo(5001 + index, LotteryRewardMasterInfo.CharacterRewardType, id))]);

    private LotteryService LotteryService() => new(
        _playerRepositoryMock.Object, _masterDataProviderMock.Object, _randomProviderMock.Object, _timeProviderMock.Object);

    private PlayerService PlayerService() => new(
        _playerRepositoryMock.Object,
        new Mock<IDeviceAccountRepository>().Object,
        _masterDataProviderMock.Object,
        _randomProviderMock.Object,
        _timeProviderMock.Object);

    [Fact(DisplayName = "Drawing an unknown lottery should fail with lottery not found")]
    public async Task Test1()
    {
        When("I draw lottery 123, which master data does not have");
        var draw = () => LotteryService().DrawAsync(Defaults.PlayerId, 123);

        Then("I expect a lottery not found error");
        (await draw.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.LotteryNotFound);
    }

    [Fact(DisplayName = "Drawing the tutorial lottery should show results but neither grant characters nor save the player")]
    public async Task Test2()
    {
        Given("the tutorial lottery");
        GivenLottery(Player.TutorialLotteryId, rewardCount: 1, limitDrawCount: 1);

        When("I draw it three times, as rerolls");
        LotteryDrawOutcome outcome = null!;
        for (var draw = 0; draw < 3; draw++)
        {
            outcome = await LotteryService().DrawAsync(Defaults.PlayerId, Player.TutorialLotteryId);
        }

        Then("I expect a new character in the results, none granted and nothing saved");
        outcome.Results.Should().ContainSingle().Which.IsNewGained.Should().BeTrue();
        outcome.GrantedCharacters.Should().BeEmpty();
        _player.Characters.Should().BeEmpty();
        _playerRepositoryMock.Verify(a => a.UpdateAsync(It.IsAny<Player>()), Times.Never());
    }

    [Fact(DisplayName = "Drawing a character the player already owns should not add another copy")]
    public async Task Test3()
    {
        Given("a lottery that always gives the companion, which the player owns");
        GivenRewards(OwnedCharacterId);

        When("I draw it");
        var outcome = await LotteryService().DrawAsync(Defaults.PlayerId, PaidLotteryId);

        Then("I expect a result that is not new, and no character granted");
        outcome.Results.Should().ContainSingle().Which.IsNewGained.Should().BeFalse();
        outcome.GrantedCharacters.Should().BeEmpty();
        _player.Characters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Drawing the same new character twice in one draw should grant it once")]
    public async Task Test4()
    {
        Given("a two-reward lottery that always gives the same new character");
        GivenLottery(PaidLotteryId, rewardCount: 2, limitDrawCount: 0);

        When("I draw it");
        var outcome = await LotteryService().DrawAsync(Defaults.PlayerId, PaidLotteryId);

        Then("I expect the first result new, the second not, and one character granted");
        outcome.Results.Select(result => result.IsNewGained).Should().Equal(true, false);
        _player.Characters.Should().ContainSingle().Which.MasterCharacterId.Should().Be(NewCharacterId);
    }

    [Fact(DisplayName = "Drawing past the draw limit should fail")]
    public async Task Test5()
    {
        Given("a lottery limited to one draw, already drawn once");
        GivenLottery(PaidLotteryId, rewardCount: 1, limitDrawCount: 1);
        await LotteryService().DrawAsync(Defaults.PlayerId, PaidLotteryId);

        When("I draw it again");
        var draw = () => LotteryService().DrawAsync(Defaults.PlayerId, PaidLotteryId);

        Then("I expect a limit reached error");
        (await draw.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.LotteryLimitReached);
    }

    [Fact(DisplayName = "The tutorial lottery should only grant a character from its pool")]
    public async Task Test6()
    {
        Given("the tutorial lottery, whose pool does not have character 600299999999");
        GivenLottery(Player.TutorialLotteryId, rewardCount: 1, limitDrawCount: 1);

        When("I confirm the tutorial lottery with that character");
        var confirm = () => PlayerService().GrantTutorialCharacterAsync(Defaults.PlayerId, 600299999999);

        Then("I expect a tutorial lottery error and no character granted");
        (await confirm.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.TutorialLotteryInvalid);
        _player.Characters.Should().BeEmpty();
    }

    [Fact(DisplayName = "The tutorial lottery should grant one character only, and repeat that answer on a retry")]
    public async Task Test7()
    {
        Given("the tutorial lottery, whose pool has two characters");
        GivenLottery(Player.TutorialLotteryId, rewardCount: 1, limitDrawCount: 1);
        GivenRewards(NewCharacterId, 600210302002);

        When("I confirm it with the first character, retry, then try the second");
        var granted = await PlayerService().GrantTutorialCharacterAsync(Defaults.PlayerId, NewCharacterId);
        var retried = await PlayerService().GrantTutorialCharacterAsync(Defaults.PlayerId, NewCharacterId);
        var second = () => PlayerService().GrantTutorialCharacterAsync(Defaults.PlayerId, 600210302002);

        Then("I expect the same character twice, the second pick refused, and one character in the roster");
        retried.Should().Be(granted);
        (await second.Should().ThrowAsync<GameException>()).Which.ErrorType.Should().Be(GameErrorType.TutorialLotteryInvalid);
        _player.Characters.Should().ContainSingle().Which.MasterCharacterId.Should().Be(NewCharacterId);
    }
}
