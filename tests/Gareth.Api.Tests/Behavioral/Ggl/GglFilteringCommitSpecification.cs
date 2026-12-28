using Gareth.Api.Tests.TestModels.Ggl;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglFilteringCommitSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GglFilteringCommitSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Ggl filtering commit should accept the commit with an empty entry when requested with ")]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Test1(string method)
    {
        When("I commit the filtering");
        var response = await _httpClient.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), "/v1.0/moderate/filtering/commit"),
            TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with an empty entry");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestEmptyEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new TestEmptyEntryViewModel(),
        });
    }
}
