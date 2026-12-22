using Gareth.Domain.Missions;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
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

    [Fact(DisplayName = "Player should move its friend missions to the friend count it is told, and leave them alone until told")]
    public void Test2()
    {
        Given("a new player");
        var player = TestPlayers.With();

        When("I settle its missions before and after telling it it has three friends");
        var untold = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);
        var counted = player.CountFriends(3);
        var missions = player.SettleMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the mission untouched at first, then at three of five");
        untold.Should().Equal(new MissionProgress(FriendMissionId, 0, MissionStatus.Progress));
        counted.Count.Should().Be(3);
        missions.Should().Equal(new MissionProgress(FriendMissionId, 3, MissionStatus.Progress));
        counted.WithMissions(missions).Missions.Should().Equal(missions);
    }

    [Fact(DisplayName = "Player should offer as a friend's helper the character in the support slot of the asked attribute, with what it wears")]
    public void Test3()
    {
        Given("a player whose Fire slot holds their second starter, and no other slot is set");
        var player = TestPlayers.With(parts => parts with
        {
            PartyBook = new PartyBook(null, 1, supportSlots: [new SupportPartySlot(4, "c00000002", 0), new SupportPartySlot(5, "c00000099", 0)]),
        });

        When("I ask for its Fire helper, its Water helper, and the Earth helper it no longer has");
        var fire = player.SupporterFor(4);
        var water = player.SupporterFor(2);
        var earth = player.SupporterFor(5);

        Then("I expect the second starter for Fire, and the avatar for the unset Water slot and the gone Earth one");
        earth.Character.Record.CharacterId.Should().Be("c00000001");
        fire.Attribute.Should().Be(4);
        fire.Character.Record.CharacterId.Should().Be("c00000002");
        fire.MemoryGem.Should().BeNull();
        fire.Equipments.Should().BeEmpty();
        water.Attribute.Should().Be(2);
        water.Character.Record.CharacterId.Should().Be("c00000001");
    }

    #region Helpers

    private static Party Party(int partyId, long titleId) => new(partyId, [], [], titleId, 0, 0);

    #endregion
}
