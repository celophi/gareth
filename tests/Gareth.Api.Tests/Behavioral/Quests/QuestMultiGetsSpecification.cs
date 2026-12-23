namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestMultiGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public QuestMultiGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        webApplicationFactory.MockSignedRequests();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi gets should answer with no rooms, since Gareth has no co-op rooms")]
    public async Task Test1()
    {
        When("I call it");
        var response = await _httpClient.PostGameAsync("/api/quest/multi/gets", _request, Defaults.PlayerId);

        Then("I expect the empty answer");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be("""{"code":0,"rooms":[]}""");
    }
}
