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

    [Fact(DisplayName = "Get web page should declare an inline icon, since the game's web view shows an error dialog when any request the page makes fails")]
    public async Task Test2()
    {
        When("I open the in-game web page");
        var response = await _httpClient.GetAsync("/web/announcement", TestContext.Current.CancellationToken);

        Then("I expect the page to name a data icon, so the web view never asks for one");
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("<link rel=\"icon\" href=\"data:,\">");
    }

    [Fact(DisplayName = "Get web page should answer a client patched with a region, which puts the region before the page's path")]
    public async Task Test4()
    {
        When("I open the in-game web page the way a client patched for the Americas asks for it");
        var response = await _httpClient.GetAsync("/us////////////web/announcement", TestContext.Current.CancellationToken);

        Then("I expect the page");
        response.ShouldBeOk();
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should().Contain("No notices on this server.");
    }

    [Fact(DisplayName = "Get favicon should return no content instead of not found, since the game's web view shows an error dialog for a failed request")]
    public async Task Test3()
    {
        When("I get the favicon");
        var response = await _httpClient.GetAsync("/favicon.ico", TestContext.Current.CancellationToken);

        Then("I expect no content");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NoContent);
    }
}
