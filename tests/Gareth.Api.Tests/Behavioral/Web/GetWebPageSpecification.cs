namespace Gareth.Api.Tests.Behavioral.Web;

public class GetWebPageSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GetWebPageSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Get web page should return the no notices page for ")]
    [InlineData("the notices page", "/web/notice")]
    [InlineData("a nested page with a query", "/web/notice/detail/12?lang=en")]
    public async Task Test1(string _, string path)
    {
        When("I open the in-game web page");
        var response = await _httpClient.GetAsync(path, TestContext.Current.CancellationToken);

        Then("I expect an html page that says there are no notices");
        response.ShouldBeOk();
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("No notices on this server.");
    }
}
