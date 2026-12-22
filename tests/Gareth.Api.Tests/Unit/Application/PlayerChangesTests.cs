using Gareth.Application.Players;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Application;

public class PlayerChangesTests
{
    private static readonly LotteryMasterInfo FreeLottery = new(6002300101, 6001003001, 3, 1, 0, 1, 0, 0, 0, 0, 0);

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
        _masterDataProviderMock.Setup(a => a.Missions).Returns([.. TestMissionMasterData.Missions.Where(mission => mission.MasterMissionId == TestMissionMasterData.LotteryMissionId)]);
        _masterDataProviderMock
            .Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => TestMissionMasterData.Missions.FirstOrDefault(mission => mission.MasterMissionId == id));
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
        outcome.Missions.Should().ContainSingle(mission => mission.MasterMissionId == TestMissionMasterData.LotteryMissionId)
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
        _player.MissionRecords.Should().ContainSingle(record => record.MasterMissionId == TestMissionMasterData.LotteryMissionId)
            .Which.Count.Should().Be(1);
        _playerRepositoryMock.Verify(a => a.TryUpdateAsync(_player), Times.Once());
    }

    private LotteryDrawOutcome Draw(Player player) =>
        player.DrawLottery(FreeLottery, _masterDataProviderMock.Object, _randomProviderMock.Object, Defaults.UtcNow);
}
