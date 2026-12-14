namespace Gareth.Api.Tests.Behavioral.Ggl;

public class CommitFilteringSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public CommitFilteringSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Commit filtering should accept the commit with an empty entry when requested with ")]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Test1(string method)
    {
        When("I commit the filtering");
        var response = await _httpClient.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), "/v1.0/moderate/filtering/commit"),
            TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with an empty entry");
        await response.ShouldBeOkWithJsonAsync(
            """{"result":"OK","code":0,"message":"","entry":{}}""");
    }
}
