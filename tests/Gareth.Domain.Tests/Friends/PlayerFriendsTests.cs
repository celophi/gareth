using Gareth.Domain.Missions;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Friends;

public class PlayerFriendsTests
{
    private const long FriendMissionId = 8001013102;
    private const long TitleId = 15001010002;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    public PlayerFriendsTests()
    {
        _masterDataProviderMock
            .Setup(a => a.Missions)
            .Returns([new(FriendMissionId, MissionMasterInfo.NormalCategory, MissionTypes.FriendCount, 0, 5, string.Empty, string.Empty, 0, 1, ReleaseWindow.Always)]);
        _masterDataProviderMock
            .Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => _masterDataProviderMock.Object.Missions.FirstOrDefault(mission => mission.MasterMissionId == id));
    }

    [Fact(DisplayName = "Player should show other players a card with the title on the selected party, and when it registered if it was never seen")]
    public void Test1()
    {
        Given("a player whose second party, the selected one, shows a title");
        var player = TestPlayers.With(parts => parts with
        {
            Profile = new PlayerProfile("Quilta", string.Empty, Gender.Female, 600100011102),
            PartyBook = new PartyBook([Party(1, 0), Party(2, TitleId)], 2),
        });

        When("I look at its card");
        var card = player.Card;

        Then("I expect its name, favourite, title and registration time");
        card.Should().Be(new PlayerCard(
            AccountNumber.From(Defaults.AccountNumber), "Quilta", UserRank.Starting, 600100011102, TitleId, Defaults.RegisteredAt, Defaults.RegisteredAt));
        card.UserId.Value.Should().Be(1_000_000 + Defaults.AccountNumber);
    }

    [Fact(DisplayName = "Player should leave its friend missions alone when it has not been told its friend count")]
    public void Test2()
    {
        Given("a new player");
        var player = TestPlayers.With();

        When("I refresh its missions");
        var untold = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the mission untouched");
        untold.Should().Equal(new MissionProgress(FriendMissionId, 0, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Player should count the friends it is told it has")]
    public void Test3()
    {
        Given("a new player whose missions were refreshed");
        var player = TestPlayers.With();
        player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        When("I tell it it has three friends");
        var counted = player.CountFriends(3);

        Then("I expect three friends counted");
        counted.Count.Should().Be(3);
    }

    [Fact(DisplayName = "Player should move its friend missions to the friend count it is told")]
    public void Test4()
    {
        Given("a new player whose missions were refreshed, told it has three friends");
        var player = TestPlayers.With();
        player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);
        var counted = player.CountFriends(3);

        When("I settle its missions");
        var missions = player.SettleMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the mission at three of five");
        missions.Should().Equal(new MissionProgress(FriendMissionId, 3, MissionStatus.Progress));
        counted.WithMissions(missions).Missions.Should().Equal(missions);
    }

    #region Helpers

    private static Party Party(int partyId, long titleId) => new(partyId, [], [], titleId, 0, 0);

    #endregion
}
