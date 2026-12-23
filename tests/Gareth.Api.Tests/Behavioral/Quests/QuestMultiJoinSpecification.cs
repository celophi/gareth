namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestMultiJoinSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public QuestMultiJoinSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        webApplicationFactory.MockSignedRequests();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi join should answer with the room not found, since Gareth has no co-op rooms")]
    public async Task Test1()
    {
        When("I call it");
        var response = await _httpClient.PostGameAsync("/api/quest/multi/join", _request, Defaults.PlayerId);

        Then("I expect the empty answer");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be("""{"code":11010001,"room":null}""");
    }
}
