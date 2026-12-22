namespace Gareth.Api.Tests.Behavioral.Quests;

public class OfflineCoopSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public OfflineCoopSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        webApplicationFactory.MockSignedRequests();


        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Co-op and email calls should answer with nothing found, since Gareth has no co-op rooms or email linking, when the client calls ")]
    [InlineData("/api/quest/multi/gets", """{"code":0,"rooms":[]}""")]
    [InlineData("/api/quest/multi/join", """{"code":11010001,"room":null}""")]
    [InlineData("/api/user/bridge", """{"code":0,"token":"","missions":[]}""")]
    public async Task Test1(string path, string expected)
    {
        When("I call the path");
        var response = await _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

        Then("I expect the empty answer");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be(expected);
    }
}
