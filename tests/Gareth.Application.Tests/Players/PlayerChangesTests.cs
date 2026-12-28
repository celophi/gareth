using Gareth.Application.Players;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Tests.Players;

public class PlayerChangesTests
{
    private static readonly LotteryMasterInfo FreeLottery = new(6002300101, 6001003001, 3, 1, 0, 1, 0, 0, 0, 0, 0);

    private static readonly MissionMasterInfo LotteryMission =
        new(8001010302, MissionMasterInfo.NormalCategory, MissionTypes.LotteryCount, 0, 10, string.Empty, string.Empty, 0, 1, ReleaseWindow.Always);

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IPlayerRepository> _playerRepositoryMock = new();
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IRandomProvider> _randomProviderMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly PlayerChanges _changes;

    public PlayerChangesTests()
    {
        _playerRepositoryMock.Setup(a => a.GetByNumberAsync(It.IsAny<AccountNumber>())).ReturnsAsync(() => _player);
        _playerRepositoryMock.Setup(a => a.TryUpdateAsync(It.IsAny<Player>())).ReturnsAsync(true);
        _masterDataProviderMock.Setup(a => a.Missions).Returns([LotteryMission]);
        _masterDataProviderMock.Setup(a => a.FindMission(LotteryMission.MasterMissionId)).Returns(LotteryMission);
        _masterDataProviderMock.Setup(a => a.RateGroupsOf(It.IsAny<long>())).Returns([new LotteryRateGroup(8, 10000)]);
        _masterDataProviderMock.Setup(a => a.RewardsOf(It.IsAny<long>())).Returns([new LotteryRewardMasterInfo(1, 2, 999)]);
        _timeProviderMock.Setup(a => a.GetUtcNow()).Returns(Defaults.UtcNow);
        _changes = new PlayerChanges(_playerRepositoryMock.Object, _masterDataProviderMock.Object, _timeProviderMock.Object);
    }

    [Fact(DisplayName = "Player changes should count a change's missions once, after it, and report them with its outcome")]
    public async Task Test1()
    {
        When("I apply a lottery draw");
        var outcome = await _changes.ApplyAsync(UserId.Parse(Defaults.PlayerId), Draw);

        Then("I expect the lottery mission counted once, in the outcome, and the player saved");
        outcome.Missions.Should().ContainSingle(mission => mission.MasterMissionId == LotteryMission.MasterMissionId)
            .Which.Progress.Should().Be(1);
        _player.HasMissionsToSettle.Should().BeFalse();
        _playerRepositoryMock.Verify(a => a.TryUpdateAsync(_player), Times.Once());
    }

    [Fact(DisplayName = "Player changes should count and save a change's missions even when its outcome cannot report them")]
    public async Task Test2()
    {
        When("I apply a lottery draw but keep only its number of results");
        var results = await _changes.ApplyAsync(UserId.Parse(Defaults.PlayerId), player => Draw(player).Results.Count);

        Then("I expect the draw's result, the lottery mission counted once, and the player saved");
        results.Should().Be(1);
        _player.HasMissionsToSettle.Should().BeFalse();
        _player.MissionRecords.Should().ContainSingle(record => record.MasterMissionId == LotteryMission.MasterMissionId)
            .Which.Count.Should().Be(1);
        _playerRepositoryMock.Verify(a => a.TryUpdateAsync(_player), Times.Once());
    }

    [Fact(DisplayName = "Player changes should save a replacement in place of the player, with its missions counted")]
    public async Task Test3()
    {
        Given("a replacement that still has a lottery mission to count");
        var replacement = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
        Draw(replacement);

        When("I replace the player with it");
        var saved = await _changes.ReplaceAsync(UserId.Parse(Defaults.PlayerId), _ => replacement);

        Then("I expect only the replacement saved, with nothing left to count");
        saved.Should().BeSameAs(replacement);
        replacement.HasMissionsToSettle.Should().BeFalse();
        _playerRepositoryMock.Verify(a => a.TryUpdateAsync(It.Is<Player>(player => ReferenceEquals(player, replacement))), Times.Once());
        _playerRepositoryMock.Verify(a => a.TryUpdateAsync(It.IsAny<Player>()), Times.Once());
    }

    [Fact(DisplayName = "Player changes should ask for the replacement again when another request saved the player first")]
    public async Task Test4()
    {
        Given("another request saves the player before the first try does");
        _playerRepositoryMock.SetupSequence(a => a.TryUpdateAsync(It.IsAny<Player>())).ReturnsAsync(false).ReturnsAsync(true);
        var asked = 0;

        When("I replace the player");
        await _changes.ReplaceAsync(UserId.Parse(Defaults.PlayerId), player =>
        {
            asked++;

            return player;
        });

        Then("I expect the player loaded again and the replacement made from it");
        asked.Should().Be(2);
        _playerRepositoryMock.Verify(a => a.GetByNumberAsync(It.IsAny<AccountNumber>()), Times.Exactly(2));
    }

    private LotteryDrawOutcome Draw(Player player) =>
        player.DrawLottery(FreeLottery, _masterDataProviderMock.Object, _randomProviderMock.Object, Defaults.UtcNow);
}
