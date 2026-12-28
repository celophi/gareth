using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserBridgeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
    };

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public UserBridgeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        mocks.Database.MockPlayerStore(() => _player, saved => _player = saved);
        webApplicationFactory.Mock<IMasterDataProvider>().SetUpCountedMission(MissionTypes.EmailRegistration);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User bridge should answer with an empty token, since Gareth has no email linking")]
    public async Task Test1()
    {
        When("I open Email Registration");
        var response = await _httpClient.PostGameAsync("/api/user/bridge", _request, Defaults.PlayerId);

        Then("I expect an empty token");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestUserBridgeResponseViewModel>();
        body.Token.Should().BeEmpty();
        await response.ShouldContainNoNullsAsync();
    }

    [Fact(DisplayName = "User bridge should count the Email Registration mission and send its progress")]
    public async Task Test2()
    {
        When("I open Email Registration");
        var response = await _httpClient.PostGameAsync("/api/user/bridge", _request, Defaults.PlayerId);

        Then("I expect the mission counted once and saved");
        var reply = await response.ReadGameContentAsAsync<TestUserBridgeResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(1);
        _player.Missions.Should().ContainEquivalentOf(Record(CountedMissionId, 1, MissionStatus.Progress));
    }
}
