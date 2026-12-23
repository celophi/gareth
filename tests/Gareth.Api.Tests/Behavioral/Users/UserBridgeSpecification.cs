namespace Gareth.Api.Tests.Behavioral.Users;

public class UserBridgeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public UserBridgeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        webApplicationFactory.MockSignedRequests();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User bridge should answer with an empty token, since Gareth has no email linking")]
    public async Task Test1()
    {
        When("I call it");
        var response = await _httpClient.PostGameAsync("/api/user/bridge", _request, Defaults.PlayerId);

        Then("I expect the empty answer");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be("""{"code":0,"token":"","missions":[]}""");
    }
}
