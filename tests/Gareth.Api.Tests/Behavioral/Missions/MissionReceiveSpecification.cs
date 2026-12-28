using Gareth.Api.Tests.TestModels.Missions;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Missions;

public class MissionReceiveSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 1000,
        Missions =
        [
            Record(LoginSevenId, 9, MissionStatus.Clear),
            Record(TitleMissionId, 1, MissionStatus.Clear),
            Record(FixedEquipmentMissionId, 1, MissionStatus.Clear),
            Record(CharacterMissionId, 1, MissionStatus.Clear),
            Record(StampMissionId, 1, MissionStatus.Clear),
        ],
        MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
        Points = [Balance(MissionPointId, 8)],
    };

    private readonly TestMissionReceiveRequestViewModel _request = new()
    {
        MasterMissionIds = [LoginSevenId],
        Hdr = Defaults.Hdr,
    };

    public MissionReceiveSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMissions();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Mission receive should mark the mission received, pay its reward and add its mission point")]
    public async Task Test1()
    {
        When("I receive the cleared 7-day login mission");
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect it received, its 50 gems paid and the mission point total at 9");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.ShouldContainNoNulls();
        body.GetProperty("updatedMissions").EnumerateArray().Should().Contain(mission =>
            mission.GetRawText() == $$"""{"masterMissionId":{{LoginSevenId}},"progress":7,"status":3}""");
        body.GetProperty("updatedPoints").GetRawText().Should().Be($$"""[{"masterPointId":{{MissionPointId}},"quantity":9}]""");
        body.GetProperty("reward").GetProperty("gems").GetRawText().Should().Contain("1050");
        _player.Gems.Should().Be(1050);
        _player.Missions.Should().Contain(Record(LoginSevenId, 9, MissionStatus.Received));
    }

    [Fact(DisplayName = "Mission receive should open the next step of the chain with the count carried over")]
    public async Task Test2()
    {
        When("I receive the 7-day login mission after 9 logins");
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect the 14-day login mission sent at 9");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedMissions").EnumerateArray().Should().Contain(mission =>
            mission.GetRawText() == $$"""{"masterMissionId":{{LoginFourteenId}},"progress":9,"status":1}""");
        _player.Missions.Should().Contain(Record(LoginFourteenId, 9, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Mission receive should pay 100 gems for each mission level gained")]
    public async Task Test3()
    {
        When("I receive two missions at 8 mission points, which reaches level 2 at 10");
        _request.MasterMissionIds = [LoginSevenId, TitleMissionId];
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect the 50 gem reward and 100 gems for the new level");
        response.ShouldBeOk();
        _player.Gems.Should().Be(1150);
        _player.Points.Single(point => point.MasterId == MissionPointId).Quantity.Should().Be(10);
    }

    [Fact(DisplayName = "Mission receive should give the title of a title reward")]
    public async Task Test4()
    {
        When("I receive the mission that pays a title");
        _request.MasterMissionIds = [TitleMissionId];
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect the title in the reward and kept by the player");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("reward").GetProperty("titles").GetRawText().Should().Be($$"""[{"masterUserTitleId":{{TitleId}}}]""");
        _player.TitleIds.Should().Equal(TitleId);
    }

    [Fact(DisplayName = "Mission receive should give fixed equipment at its level with its sub-options")]
    public async Task Test5()
    {
        When("I receive the mission that pays fixed equipment");
        _request.MasterMissionIds = [FixedEquipmentMissionId];
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect a level 12 star three piece with the two fixed sub-options");
        var body = await response.ReadGameJsonAsync();
        var equipment = body.GetProperty("reward").GetProperty("equipments").EnumerateArray().Single();
        equipment.GetProperty("masterEquipmentId").GetInt64().Should().Be(FixedMasterEquipmentId);
        equipment.GetProperty("level").GetInt32().Should().Be(12);
        var saved = _player.Equipments.Single();
        saved.Rarity.Should().Be(3);
        saved.Exp.Should().Be(1100);
        saved.MasterEquipmentMainOptionId.Should().Be(3004010101);
        saved.SubOptions.Select(subOption => (subOption.MasterEquipmentSubOptionId, subOption.Value, subOption.ValueUpCount))
            .Should().Equal((3006030102, 10620, 2), (3006030611, 10230, 0));
    }

    [Fact(DisplayName = "Mission receive should give a character reward")]
    public async Task Test6()
    {
        When("I receive the mission that pays a character");
        _request.MasterMissionIds = [CharacterMissionId];
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect the character in the reward and in the roster");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("reward").GetProperty("characters").EnumerateArray().Single()
            .GetProperty("masterCharacterId").GetInt64().Should().Be(RewardCharacterId);
        _player.Characters.Should().Contain(character => character.MasterCharacterId == RewardCharacterId);
    }

    [Fact(DisplayName = "Mission receive should skip missions that are not cleared")]
    public async Task Test7()
    {
        When("I receive the 14-day login mission, which is locked, and the rank mission, which is not cleared");
        _request.MasterMissionIds = [LoginFourteenId, RankFiveId];
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect nothing received and nothing paid");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedPoints").GetArrayLength().Should().Be(0);
        _player.Gems.Should().Be(1000);
        _player.Missions.Should().NotContain(mission => mission.Status == (int)MissionStatus.Received);
    }

    [Fact(DisplayName = "Mission receive should send a reward that the game data marks as a gift to the gift box, as an event mission")]
    public async Task Test8()
    {
        Given("a cleared event mission that pays 300 gems as a gift");
        const long eventMissionId = 8001039001;
        const long giftGroupId = 420055000001;
        IReadOnlyList<MissionMasterInfo> missions =
        [
            .. TestMissionMasterData.Missions,
            new(eventMissionId, MissionMasterInfo.EventCategory, MissionTypes.QuestClear, 0, 1, string.Empty, string.Empty, giftGroupId, 1, ReleaseWindow.Always),
        ];
        _masterDataProviderMock.Setup(a => a.Missions).Returns(missions);
        _masterDataProviderMock.Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(giftGroupId))
            .Returns([new QuestRewardMasterInfo(9, giftGroupId, RewardType.Gem, 0, 300, IsGift: true)]);
        _player = _player with { Missions = [Record(eventMissionId, 1, MissionStatus.Clear)] };

        When("I receive it");
        _request.MasterMissionIds = [eventMissionId];
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect the gems in the gift box, sent as an event mission, and the player's gems unchanged");
        var body = await response.ReadGameJsonAsync();
        var gift = body.GetProperty("reward").GetProperty("gifts").EnumerateArray().Should().ContainSingle().Subject;
        gift.GetProperty("itemCount").GetInt32().Should().Be(300);
        gift.GetProperty("masterReasonId").GetInt64().Should().Be(430000210003);
        _player.Gifts.Should().ContainSingle();
        _player.Gems.Should().Be(1000);
    }

    [Fact(DisplayName = "Mission receive should give the stamps of a stamp reward")]
    public async Task Test9()
    {
        When("I receive the mission that pays a stamp group");
        _request.MasterMissionIds = [StampMissionId];
        var response = await _httpClient.PostGameAsync("/api/mission/receive", _request, Defaults.PlayerId);

        Then("I expect the stamp group in the reward and kept by the player");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("reward").GetProperty("stamps").GetRawText().Should().Be($$"""[{"masterMultiStampGroupId":{{StampGroupId}}}]""");
        _player.StampGroupIds.Should().Equal(StampGroupId);
    }
}
