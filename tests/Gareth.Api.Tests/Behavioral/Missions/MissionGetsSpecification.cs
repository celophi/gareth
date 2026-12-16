using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Missions;

public class MissionGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public MissionGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Mission gets should return no missions, since missions are not implemented")]
    public async Task Test1()
    {
        When("I get the missions");
        var response = await _httpClient.PostGameAsync("/api/mission/gets", _request, Defaults.PlayerId);

        Then("I expect an empty mission list");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be("""{"code":0,"missions":[]}""");
    }
}
