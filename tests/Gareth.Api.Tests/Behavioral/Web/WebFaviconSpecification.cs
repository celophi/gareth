namespace Gareth.Api.Tests.Behavioral.Web;

public class WebFaviconSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public WebFaviconSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Web favicon should return no content instead of not found, since the game's web view shows an error dialog for a failed request")]
    public async Task Test1()
    {
        When("I get the favicon");
        var response = await _httpClient.GetAsync("/favicon.ico", TestContext.Current.CancellationToken);

        Then("I expect no content");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NoContent);
    }
}
