namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestSupporterGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;


    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public QuestSupporterGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        webApplicationFactory.MockSignedRequests();



        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest supporter gets should return no supporters, since friends are not implemented")]
    public async Task Test1()
    {
        When("I get the quest supporters");
        var response = await _httpClient.PostGameAsync("/api/quest/supporter/gets", _request, Defaults.PlayerId);

        Then("I expect an empty supporter list");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be("""{"code":0,"supporters":[]}""");
    }
}
