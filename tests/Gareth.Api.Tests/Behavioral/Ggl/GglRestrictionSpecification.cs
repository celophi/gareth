using Gareth.Api.Tests.TestModels.Ggl;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglRestrictionSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    public GglRestrictionSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Ggl restriction should return no restrictions under entry when requested with ")]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Test1(string method)
    {
        When("I get the restrictions");
        var response = await _httpClient.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), "/v1.0/moderate/restriction"),
            TestContext.Current.CancellationToken);

        Then("I expect the response to be ok with an empty restriction list");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestRestrictionEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new TestRestrictionEntryViewModel { Restriction = [] },
        });
    }
}
